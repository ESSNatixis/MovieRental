namespace MovieRental.PaymentProviders
{
    public class MbWayProvider : IPaymentProvider
    {
        public string ProviderName => "MBWay";

        public Task<bool> Pay(decimal amount)
        {
            //ignore this implementation - simulates payment processing
            //In real implementation, this would call MBWay API
            return Task.FromResult(true);
        }
    }
}
