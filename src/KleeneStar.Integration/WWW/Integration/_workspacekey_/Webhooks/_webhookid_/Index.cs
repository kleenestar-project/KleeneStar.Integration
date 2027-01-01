using KleeneStar.Core.WebScope;
using KleeneStar.Integration.WebParameter;
using WebExpress.WebApp.WebPage;
using WebExpress.WebApp.WebScope;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Integration.WWW.Integration._workspacekey_.Webhooks._webhookid_
{
    /// <summary>
    /// Changes a webhook of the workspace, named by its id in the address.
    /// </summary>
    /// <remarks>
    /// The form is the one of a new webhook (<see cref="Add.Render"/>), loaded with the stored
    /// webhook; the page guards itself there.
    /// </remarks>
    [WebIcon<IconLink>]
    [Title("kleenestar.integration:integration.webhook.title")]
    [SegmentGuid<WebhookIdParameter>]
    [Scope<IScopeGeneral>]
    [Scope<IScopeWorkspaceAdministration>]
    public sealed class Index : IPage<VisualTreeWebApp>, IScopeGeneral, IScopeWorkspaceAdministration
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Index()
        {
        }

        /// <summary>
        /// Processing of the resource.
        /// </summary>
        /// <param name="renderContext">The context for rendering the page.</param>
        /// <param name="visualTree">The visual tree of the web application.</param>
        public void Process(IRenderContext renderContext, VisualTreeWebApp visualTree)
        {
            Add.Render(renderContext, visualTree, renderContext.Request.GetParameter<WebhookIdParameter>()?.Value ?? string.Empty);
        }
    }
}
