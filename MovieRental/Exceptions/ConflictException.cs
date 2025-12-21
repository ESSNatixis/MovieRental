namespace MovieRental.Exceptions
{
    /// <summary>
    /// Exception thrown when a business rule conflict occurs (e.g., duplicate entries, state conflicts)
    /// </summary>
    public class ConflictException : Exception
    {
        public string? ResourceName { get; }
        public object? ConflictingValue { get; }

        public ConflictException(string message) : base(message)
        {
        }

        public ConflictException(string message, string resourceName, object conflictingValue) 
            : base(message)
        {
            ResourceName = resourceName;
            ConflictingValue = conflictingValue;
        }
    }
}
