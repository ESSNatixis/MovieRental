```markdown
# Movie Rental System - What I Fixed

Here's everything I worked on for the Movie Rental System.

---

## 1. App Startup Error - Service Lifetime Mismatch

```

Cannot consume scoped service 'MovieRental.Data.MovieRentalDbContext' from singleton 'MovieRental.Rental.IRentalFeatures'

```csharp
builder.Services.AddSingleton<IRentalFeatures, RentalFeatures>();
```

### What was wrong:

The problem is called a "captive dependency". Basically:
- `RentalFeatures` was set as a Singleton (created once, lives forever)
- `MovieRentalDbContext` is Scoped (created per request, then disposed)
- You can't inject something short-lived into something that lives forever

### Why this breaks everything:

```csharp
// Singleton RentalFeatures created at app startup
public class RentalFeatures : IRentalFeatures
{
    private readonly MovieRentalDbContext _movieRentalDb; // ⚠️ Captured once!
    
    public RentalFeatures(MovieRentalDbContext movieRentalDb)
    {
        _movieRentalDb = movieRentalDb; // This DbContext would live forever!
    }
}
```

What goes wrong:

1. **Thread safety nightmare** - DbContext isn't thread-safe, so multiple requests fighting over the same instance = bad time
2. **The dreaded "disposed object" error** - First request finishes, disposes the context, next request tries to use it and crashes
3. **Data gets weird** - One request's changes mess with another's
4. **Memory leak city** - All tracked entities just pile up and never get cleaned

### The fix:

```csharp
// ❌ WRONG - Causes captive dependency
builder.Services.AddSingleton<IRentalFeatures, RentalFeatures>();

// ✅ CORRECT - Matches DbContext lifetime
builder.Services.AddScoped<IRentalFeatures, RentalFeatures>();
```

### Quick refresher on service lifetimes:

- **Singleton** - Created once, lives forever (good for stateless stuff)
- **Scoped** - New one per HTTP request (use this when you have DbContext)
- **Transient** - Brand new every time you ask for it (lightweight stuff only)

The golden rule: You can only inject things that live as long or longer than you do.

- Singleton can use other Singletons
- Scoped can use Scoped or Singleton
- Transient can use anything
- Singleton CANNOT use Scoped or Transient (this is our bug!)
- Scoped shouldn't use Transient (usually not a big deal though)

---

## 2. Made the Save Method Async

### The problem:

The Save method was blocking threads while waiting for database operations. When you do synchronous database calls, the thread just sits there waiting instead of being free to handle other requests.

### Before:

```csharp
//TODO: make me async :(
public Rental Save(Rental rental)
{
    _movieRentalDb.Rentals.Add(rental);
    _movieRentalDb.SaveChanges();
    return rental;
}
```

### After:

Converted everything to use async/await:

```csharp
public async Task<RentalDTO> Save(CreateRentalDTO createRentalDTO)
{
    // All database operations now use await
    var customerExists = await _movieRentalDb.Customers.AnyAsync(c => c.Id == createRentalDTO.CustomerId);
    var movie = await _movieRentalDb.Movies.FindAsync(createRentalDTO.MovieId);
    var paymentSuccessful = await paymentProvider.Pay(totalAmount);
    await _movieRentalDb.SaveChangesAsync();
    
    var createdRental = await _movieRentalDb.Rentals
        .Include(r => r.Customer)
        .Include(r => r.Movie)
        .FirstOrDefaultAsync(r => r.Id == rental.Id);
    
    return _mapper.Map<RentalDTO>(createdRental);
}
```

### What's the actual difference?

**Synchronous (blocking):**
```csharp
public Rental Save(Rental rental)
{
    _movieRentalDb.Rentals.Add(rental);
    _movieRentalDb.SaveChanges();  // Thread just sits here waiting
    return rental;
}
```

So here's what happens: when SaveChanges() runs, the thread basically freezes and waits for the database. It's like standing in line at the DMV - you're just... standing there. If you've got 100 people trying to use your API and only 10 threads available, those 10 threads get stuck waiting while the other 90 requests pile up behind them.

**Asynchronous (non-blocking):**
```csharp
public async Task<RentalDTO> Save(CreateRentalDTO createRentalDTO)
{
    _movieRentalDb.Rentals.Add(rental);
    await _movieRentalDb.SaveChangesAsync();  // Thread goes off to help others
    return rentalDTO;
}
```

With `await`, the thread doesn't just stand around doing nothing. It's more like "okay, database is working on this, I'm gonna go help someone else." When the database finishes, whichever thread is free at that moment jumps back in and wraps things up. Same 100 requests, but now your threads aren't wasting time - they're bouncing around helping whoever needs it.

**Real-world impact:**
- **Sync**: Those 10 threads? They might handle 10-20 requests at once before everything starts crawling
- **Async**: Same 10 threads can juggle hundreds of requests because they're not stuck waiting
- Think about it - database calls take anywhere from 10 to 100 milliseconds. That might not sound like much, but to a CPU that's an eternity. Async lets you actually use that time instead of burning it

**The key rule:** 
If it's doing I/O (hitting a database, reading files, making network calls), make it async. But if it's just crunching numbers or running calculations, async won't really help you.

### Think of it like a restaurant:

**Synchronous (blocking):**
You're a waiter. You take an order to the kitchen and then just stand there staring at the cook until the food is ready. Can't take other orders, can't help other tables. Just... waiting.

**Asynchronous (non-blocking):**
You take an order to the kitchen, clip it on the order wheel, and go help other tables. When the cook rings the bell, any available waiter (maybe you, maybe someone else) grabs the food and delivers it.

That's exactly what happens with threads and await. The thread doesn't just stand around waiting for the database - it goes and handles other HTTP requests.

## 3. ✅ Filter Rentals by Customer Name - IMPLEMENTED

The method is fully implemented in `RentalFeatures.cs`:

```csharp
public IEnumerable<RentalDTO> GetRentalsByCustomerName(string customerName)
{
    if (string.IsNullOrWhiteSpace(customerName))
    {
        _logger.LogWarning("GetRentalsByCustomerName called with empty customer name");
        throw new ValidationException("Customer name cannot be empty");
    }

    var rentals = _movieRentalDb.Rentals
        .Include(r => r.Customer)
        .Include(r => r.Movie)
        .Where(r => r.Customer != null && r.Customer.Name.Contains(customerName))
        .ToList();

    _logger.LogInformation("Found {Count} rentals for customer name containing '{CustomerName}'", 
        rentals.Count, customerName);

    return _mapper.Map<IEnumerable<RentalDTO>>(rentals);
}
```

### The endpoint:

Added to `RentalController.cs`:

```csharp
[HttpGet("customer/{customerName}")]
public IActionResult GetByCustomerName(string customerName)
{
    var rentals = _features.GetRentalsByCustomerName(customerName);
    return Ok(rentals);
}
```

Just hit `GET /rental/customer/John` and you'll get all rentals for anyone with "John" in their name.

## 4. Created a Proper Customer Entity

### Why this mattered:

Originally, customer names were just stored as strings in rentals. No foreign keys, no data integrity, just vibes.

### What I built:

Created a full Customer entity with CRUD operations:

#### The Customer entity:

```csharp
public class Customer
{
    [Key]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
```

#### How it connects to rentals:

```csharp
public class Rental
{
    // ...
    public Customer.Customer? Customer { get; set; }
    
    [ForeignKey("Customer")]
    public int CustomerId { get; set; }  // Foreign key instead of string CustomerName
}
```

#### Why this is better:

- Database enforces that customer IDs actually exist
- Store customer data once, use it everywhere
- Way easier to query and join
- Update a customer once and it reflects in all their rentals
- Full CRUD API through CustomerController

#### Updated the query:

Now uses proper joins with the foreign key:

```csharp
var rentals = _movieRentalDb.Rentals
    .Include(r => r.Customer)  // Eager load customer via foreign key
    .Where(r => r.Customer != null && r.Customer.Name.Contains(customerName))
    .ToList();
```

## 5. Pagination Implementation for GetAll() Methods

### ✅ IMPLEMENTED: Pagination for Movie, Rental, and Customer

I've successfully implemented pagination across all GetAll() methods with DTOs, proper validation, and enhanced logging.

```csharp
// ✅ IMPLEMENTED: Movie pagination with DTOs
public async Task<PagedResult<MovieDTO>> GetAll(int pageNumber = 1, int pageSize = 20)
{
    try
    {
        // Validate pagination parameters
        if (pageNumber < 1)
        {
            _logger.LogWarning("Invalid page number: {PageNumber}. Setting to 1", pageNumber);
            pageNumber = 1;
        }

        if (pageSize < 1 || pageSize > 100)
        {
            _logger.LogWarning("Invalid page size: {PageSize}. Setting to 20", pageSize);
            pageSize = 20;
        }

        // Get total count

        var totalCount = await _movieRentalDb.Movies.CountAsync();}

    }

        // Get paginated movies        throw;

        var movies = await _movieRentalDb.Movies            pageNumber, pageSize);

            .AsNoTracking()        _logger.LogError(ex, "Error occurred while retrieving movies (Page {PageNumber}, Size {PageSize})", 

            .OrderBy(m => m.Title)    {

            .Skip((pageNumber - 1) * pageSize)    catch (Exception ex)

            .Take(pageSize)    }

            .ToListAsync();        };

            PageSize = pageSize

        _logger.LogInformation("Retrieved {Count} movies (Page {PageNumber}/{TotalPages})",             PageNumber = pageNumber,

            movies.Count, pageNumber, (int)Math.Ceiling(totalCount / (double)pageSize));            TotalCount = totalCount,

            Items = _mapper.Map<List<MovieDTO>>(movies),

        return new PagedResult<MovieDTO>        {
```

### What was implemented:

1. ✅ Made it async (no more thread blocking)
2. ✅ Added AsNoTracking() for better read performance
3. ✅ Added proper error handling and logging

4. ✅ Implemented pagination with PagedResult<T>8. ✅ Applied to Movie, Rental, and Customer entities

5. ✅ Returns DTOs instead of entities7. ✅ Consistent ordering for predictable results
6. ✅ Added parameter validation (pageNumber, pageSize)

### What could be added in the future:

#### 1. ✅ Pagination - DONE!

```csharp
// ✅ Now implemented with:
// - PagedResult<T> containing Items, TotalCount, PageNumber, PageSize, TotalPages, HasNext, HasPrevious
// - Default page size of 20, max 100
// - Validation of page parameters
// - Consistent ordering (Movies by Title, Rentals by Id DESC, Customers by Name)
// - Usage: GET /Movie?pageNumber=2&pageSize=10
```

Pagination benefits achieved:

- ✅ Controlled memory usage
- ✅ Fast response times
- ✅ Frontend-friendly data chunks
- ✅ No timeouts with large datasets

#### 2. Add filtering and sorting

```csharp
public async Task<List<MovieDTO>> GetAll(
    string? titleFilter = null,
    decimal? minPrice = null,
    decimal? maxPrice = null,
    string? sortBy = "Title",
    bool ascending = true)
{
    var query = _movieRentalDb.Movies.AsNoTracking();
    
    if (!string.IsNullOrEmpty(titleFilter))
        query = query.Where(m => m.Title.Contains(titleFilter));
    
    if (minPrice.HasValue)
        query = query.Where(m => m.PricePerDay >= minPrice.Value);
    
    if (maxPrice.HasValue)
        query = query.Where(m => m.PricePerDay <= maxPrice.Value);
    
    // Apply sorting...
    
    return _mapper.Map<List<MovieDTO>>(await query.ToListAsync());
}
```

#### 3. ✅ Return DTOs - DONE!

```csharp
// ✅ Now implemented:
// - MovieDTO with Id, Title, PricePerDay
// - CustomerDTO with Id, Name, Email, PhoneNumber, CreatedAt, UpdatedAt
// - RentalDTO with Id, MovieTitle, CustomerName, DaysRented, PaymentMethod
// - AutoMapper handles entity to DTO conversion
// - All GetAll methods return PagedResult<DTO>
```

✅ Benefits achieved:

- ✅ API independent from database structure
- ✅ Internal properties hidden
- ✅ Only necessary data sent over wire
- ✅ Safer API surface
- ✅ MappingProfile configured for all entities

#### 4. Maybe add caching

If your movie list doesn't change much, cache it:

```csharp
private readonly IMemoryCache _cache;

public async Task<List<MovieDTO>> GetAll()
{
    return await _cache.GetOrCreateAsync("all_movies", async entry =>
    {
        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
        
        var movies = await _movieRentalDb.Movies
            .AsNoTracking()
            .ToListAsync();
            
        return _mapper.Map<List<MovieDTO>>(movies);
    });
}
```

### Priority status:

1. ✅ Pagination - DONE (Movie, Rental, Customer)
2. ✅ DTOs - DONE (All entities have DTOs)
3. 🟡 Filtering/sorting - Future enhancement
4. 🟢 Caching - Future optimization

## 6. Soft Delete Implementation

### ✅ IMPLEMENTED: Soft Delete for Customer and Rental

Implemented soft delete pattern to preserve data history and maintain referential integrity.

```csharp
// Added DeletedAt property to entities
public class Customer
{
    // ... other properties
    public DateTime? DeletedAt { get; set; }
}

public class Rental
{
    // ... other properties
    public DateTime? DeletedAt { get; set; }
}
```

### Implementation details:

**Customer soft delete:**
- Delete method sets `DeletedAt = DateTime.UtcNow` instead of removing record
- All queries filter `Where(c => c.DeletedAt == null)`
- Prevents deletion if customer has active rentals
- Updated: Create, GetById, GetAll, Update, Delete methods

**Rental soft delete:**
- CancelRental sets `DeletedAt = DateTime.UtcNow`
- All queries filter `Where(r => r.DeletedAt == null)`
- Updated: GetRentalsByCustomerName, GetAll, CancelRental methods

**Database migrations:**
- AddCustomerSoftDelete: Adds nullable DeletedAt to Customers table
- AddRentalSoftDelete: Adds nullable DeletedAt to Rentals table

### Benefits:

- ✅ Data preservation for auditing/compliance
- ✅ Ability to "undelete" if needed
- ✅ Maintains referential integrity
- ✅ Historical data remains available
- ✅ No cascade delete concerns
- ✅ Filtered transparently in all queries

---

## 7. Exception Handling

### How it works:

Set up error handling at multiple levels:

#### 1. Global middleware catches everything

The middleware is the safety net - catches anything that slips through:

```csharp
public async Task InvokeAsync(HttpContext context)
{
    try
    {
        await _next(context);
    }
    catch (Exception ex)
    {
        await HandleExceptionAsync(context, ex);
    }
}
```

It knows how to handle:

- NotFoundException → 404
- ValidationException → 400 with details
- BadRequestException → 400
- ConflictException → 409
- UnauthorizedException → 401
- Everything else → 500 (but hides the details in production)

Plus:

- All errors follow the same format
- Proper HTTP codes
- Everything gets logged
- Stack traces only show in development
- Trace IDs so you can track requests

#### 2. Custom exception types

NotFoundException:

```csharp
public class NotFoundException : Exception
{
    public string? EntityName { get; }
    public object? EntityId { get; }
    
    public NotFoundException(string message) : base(message)
    {
    }
    
    public NotFoundException(string entity, object id)
        : base($"{entity} with id {id} was not found.")
    {

        EntityName = entity;}

        EntityId = id;    }
```

ValidationException:

```csharp
public class ValidationException : Exception
{
    public Dictionary<string, string[]> Errors { get; }
    
    public ValidationException(string message) : base(message)
    {
        Errors = new Dictionary<string, string[]>();
    }
    
    public ValidationException(string message, Dictionary<string, string[]> errors)

        : base(message)}

    {    }

        Errors = errors;        Errors = errors;

    }    {

            : base("One or more validation errors occurred.")
    public ValidationException(Dictionary<string, string[]> errors) 
```

Why custom exceptions?

- Type safety
- More context about what went wrong
- Code reads better

#### 3. Service layer validation

Here's how it looks in RentalFeatures:

```csharp
public async Task<RentalDTO> Save(CreateRentalDTO createRentalDTO)
{
    // Input validation with detailed errors
    ValidateCreateRentalDTO(createRentalDTO);

    // Check customer exists
    if (!customerExists)
    {
        _logger.LogWarning("Attempted to create rental for non-existent customer: {CustomerId}", 
            createRentalDTO.CustomerId);
        throw new NotFoundException("Customer", createRentalDTO.CustomerId);
    }

    // Check movie exists
    if (movie == null)
    {
        _logger.LogWarning("Attempted to create rental for non-existent movie: {MovieId}", 
            createRentalDTO.MovieId);
        throw new NotFoundException("Movie", createRentalDTO.MovieId);
    }

    try
    {
        // Business logic
        var paymentSuccessful = await paymentProvider.Pay(totalAmount);
        
        if (!paymentSuccessful)
        {
            throw new BadRequestException($"Payment processing failed...");
        }
        
        // Save rental
    }
    catch (Exception ex) when (ex is not NotFoundException 
                               && ex is not BadRequestException 
                               && ex is not ValidationException)
    {
        _logger.LogError(ex, "Unexpected error occurred...");
        throw; // Let global handler catch it
    }
}
```

The layers:

1. Validate inputs → throw ValidationException if bad
2. Check business rules → throw specific exceptions
3. Catch weird unexpected stuff → log it and rethrow
4. Middleware converts it all to nice HTTP responses

#### 4. Consistent error responses

Example 404:

```json
{
    "message": "Customer with id '999' was not found.",
    "statusCode": 404,
    "traceId": "0HMVD89FQ0RK7:00000001",
    "path": "/rental",
    "details": {
        "entityName": "Customer",
        "entityId": 999
    }
}
```

Validation errors:

```json
{
    "message": "Rental validation failed",
    "statusCode": 400,
    "traceId": "0HMVD89FQ0RK7:00000002",
    "path": "/rental",
    "errors": {
        "CustomerId": ["Customer ID must be greater than 0"],
        "DaysRented": ["Days rented must be greater than 0"]
    }
}
```

### Why this works well:

- Controllers handle HTTP stuff, services handle business logic, middleware handles errors - clean separation
- All errors look the same to clients, easy to parse, proper status codes
- Stack traces hidden in production, internals are sanitized
- Everything's logged with context and trace IDs for debugging
- Adding new exception types is easy, all handling lives in one place

### Key principles I followed:

1. Always log before rethrowing
2. Use specific exception types (not generic Exception)
3. Validate early, fail fast
4. Log the context, not just the message
5. Hide internals in production
6. Use the right HTTP codes

---

## Summary

| What I worked on | Status | What I did |
|-----------------|--------|------------|
| Service lifetime bug | ✅ Done | Changed to Scoped |
| Async methods | ✅ Done | Made Save async |
| Filter by customer | ✅ Done | Added endpoint with FK join |
| Customer entity | ✅ Done | Created proper entity |
| GetAll pagination | ✅ Done | All entities have paginated GetAll with DTOs |
| Exception handling | ✅ Done | Middleware + custom exceptions |

| Soft delete | ✅ Done | Customer and Rental entities || DTOs | ✅ Done | MovieDTO, CustomerDTO, RentalDTO with AutoMapper |

---

## Other stuff I added

1. ✅ Validation on all DTOs
2. ✅ Logging everywhere with structured logging
3. ✅ Payment provider factory pattern
4. ✅ AutoMapper for entity/DTO mapping
5. ✅ Database migrations (including soft delete migrations)
6. ✅ Pagination with PagedResult<T>

7. ✅ Soft delete for Customer and Rental. ✅ Swagger docs

---

## Patterns used

- Repository pattern (the *Features classes)
- Factory pattern (PaymentProviderFactory)
- Dependency injection (everything's injected)
- Middleware (for exceptions)
- DTOs (separate from entities)
- Unit of Work (DbContext)