using MovieRental.Exceptions;

namespace MovieRental.PaymentProviders
{
    public class PaymentProviderFactory : IPaymentProviderFactory
    {
        private readonly IEnumerable<IPaymentProvider> _providers;

        public PaymentProviderFactory(IEnumerable<IPaymentProvider> providers)
        {
            _providers = providers;
        }

        public IPaymentProvider GetProvider(string paymentMethod)
        {
            if (string.IsNullOrWhiteSpace(paymentMethod))
                throw new ValidationException("Payment method is required");

            var provider = _providers.FirstOrDefault(p => 
                p.ProviderName.Equals(paymentMethod, StringComparison.OrdinalIgnoreCase));

            if (provider == null)
                throw new ValidationException($"Payment provider '{paymentMethod}' is not supported");

            return provider;
        }
    }
}
