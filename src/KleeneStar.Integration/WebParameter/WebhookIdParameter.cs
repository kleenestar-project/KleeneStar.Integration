using System;
using WebExpress.WebCore.WebParameter;

namespace KleeneStar.Integration.WebParameter
{
    /// <summary>
    /// The id of a webhook in the address of its page.
    /// </summary>
    public sealed class WebhookIdParameter : IParameterStatic
    {
        /// <summary>
        /// Gets the key of the parameter.
        /// </summary>
        public static string Key => "webhookid";

        /// <summary>
        /// Gets or sets the scope of the parameter.
        /// </summary>
        public ParameterScope Scope { get; set; }

        /// <summary>
        /// Gets or sets the id, as text.
        /// </summary>
        public string Value { get; set; }

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public WebhookIdParameter()
        {
        }

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="value">The id.</param>
        public WebhookIdParameter(Guid value)
        {
            Value = value.ToString();
        }

        /// <summary>
        /// Returns the key of the parameter.
        /// </summary>
        /// <returns>The key.</returns>
        public string GetKey()
        {
            return Key;
        }
    }
}
