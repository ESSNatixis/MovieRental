namespace MovieRental.PaymentProviders
{
    public class PayPalProvider : IPaymentProvider
    {
        public string ProviderName => "PayPal";

        public Task<bool> Pay(decimal amount)
        {
            //ignore this implementation - simulates payment processing
            //In real implementation, this would call PayPal API
            return Task.FromResult(true);
        }
    }
}
