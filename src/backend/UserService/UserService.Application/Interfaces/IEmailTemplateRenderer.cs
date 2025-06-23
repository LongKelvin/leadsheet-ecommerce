namespace UserService.Application.Interfaces
{
    /// <summary>
    /// Defines the contract for rendering email templates (or any HTML template)
    /// from a specified template name and a data model.
    /// This interface abstracts the underlying templating engine.
    /// </summary>
    public interface IEmailTemplateRenderer
    {
        /// <summary>
        /// Renders an HTML template asynchronously using the provided model.
        /// </summary>
        /// <typeparam name="TModel">The type of the data model to pass to the template.</typeparam>
        /// <param name="templateName">The logical name of the template (e.g., "VerificationEmail", "PasswordReset").
        /// This typically maps to a file name or identifier within the concrete rendering engine.</param>
        /// <param name="model">The data model object containing all necessary data to populate the template.</param>
        /// <returns>A Task that represents the asynchronous rendering operation,
        /// yielding the rendered HTML content as a string.</returns>
        Task<string?> RenderAsync<TModel>(string templateName, TModel model);
    }
}