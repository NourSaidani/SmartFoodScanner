
using System;

namespace SmartFoodScanner.Core.Exceptions
{
    public class ProductNotFoundException : Exception
    {
        // Constructor
        public ProductNotFoundException()
            : base("The requested product was not found.")
        {
        }

        // Constructor with custom message
        public ProductNotFoundException(string message)
            : base(message)
        {
        }
    }
}
