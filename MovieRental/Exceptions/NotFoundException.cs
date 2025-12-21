namespace MovieRental.Exceptions
{
    public class NotFoundException : Exception
    {
        public string? EntityName { get; }
        public object? EntityId { get; }

        public NotFoundException(string message) : base(message)
        {
        }

        public NotFoundException(string entity, int id) 
            : base($"{entity} with id {id} was not found.")
        {
            EntityName = entity;
            EntityId = id;
        }

        public NotFoundException(string entity, object id) 
            : base($"{entity} with id {id} was not found.")
        {
            EntityName = entity;
            EntityId = id;
        }
    }
}
