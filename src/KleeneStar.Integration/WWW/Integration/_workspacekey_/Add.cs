using KleeneStar.Core.WebUri;
using KleeneStar.Core.WebScope;
using KleeneStar.Core;
using KleeneStar.Core.WebAttribute;
using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebManager;
using KleeneStar.Core.WebParameter;
using KleeneStar.Core.WebPermission;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Integration.WebIntegration;
using KleeneStar.Integration.WebManager;
using KleeneStar.Integration.WebPermission;
using KleeneStar.Model.Entities;
using System;
using WebExpress.WebApp.WebPage;
using WebExpress.WebApp.WebScope;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;
using WebExpress.WebApp.WebControl;
using WebExpress.WebApp.WebData;
using WebExpress.WebCore.WebMessage;

namespace KleeneStar.Integration.WWW.Integration._workspacekey_
{
    /// <summary>
    /// Writes a new webhook of the workspace.
    /// </summary>
    /// <remarks>
    /// The page and the page of an existing webhook (<see cref="Webhooks._webhookid_.Index"/>)
    /// share the form (<see cref="Render"/>).
    /// </remarks>
    [WebIcon<IconPlus>]
    [Title("kleenestar.integration:integration.webhook.title")]
    [Scope<IScopeGeneral>]
    [Scope<IScopeWorkspaceAdministration>]
    public sealed class Add : IPage<VisualTreeWebApp>, IScopeGeneral, IScopeWorkspaceAdministration
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Add()
        {
        }

        /// <summary>
        /// Processing of the resource.
        /// </summary>
        /// <param name="renderContext">The context for rendering the page.</param>
        /// <param name="visualTree">The visual tree of the web application.</param>
        public void Process(IRenderContext renderContext, VisualTreeWebApp visualTree)
        {
            Render(renderContext, visualTree, null);
        }

        /// <summary>
        /// Renders the form of a webhook: a new one, or an existing one.
        /// </summary>
        /// <remarks>
        /// An existing incoming webhook shows the address and the token the other system is
        /// configured with. The secret field stays empty: left empty, the secret in use is kept, so
        /// changing the name does not break a configured system.
        /// </remarks>
        /// <param name="renderContext">The context for rendering the page.</param>
        /// <param name="visualTree">The visual tree of the web application.</param>
        /// <param name="webhookId">The id of the webhook from the address, or <see langword="null"/> for a new one.</param>
        internal static void Render(IRenderContext renderContext, VisualTreeWebApp visualTree, string webhookId)
        {
            // a plugin page guards itself: the core's route convention does not judge it
            IntegrationAuthorization.Demand(renderContext?.Request);

            string Translate(string key) => I18N.Translate(renderContext, key);

            var keyParameter = renderContext.Request.GetParameter<WorkspaceKeyParameter>();
            var workspace = CoreHub.WorkspaceManager.GetWorkspaceByKey(keyParameter?.Value);

            // the trail of the workspace's administration: application, workspace, this page
            visualTree.BreadcrumbUri = WorkspaceBreadcrumb.For(renderContext, workspace, CoreHub.GetUri<Index>()?.BindParameters(keyParameter), renderContext.Request.Uri);
            var webhook = Guid.TryParse(webhookId, out var id)
                ? IntegrationHub.WebhookManager.GetWebhook(id)
                : null;

            visualTree.Content.MainPanel.Headline.Title = "kleenestar.integration:integration.webhook.title";

            // an address naming a webhook that is gone, or one of another workspace, shows nothing
            if (workspace is null || (webhookId is not null && (webhook is null || webhook.WorkspaceId != workspace.Id)))
            {
                return;
            }

            if (webhook is { Direction: WebhookDirection.Incoming })
            {
                var address = $"{Translate("kleenestar.integration:integration.webhook.address")}: {Api._1_.Webhooks._workspacekey_.Index.AddressOf(webhook)}";
                var token = $"{Translate("kleenestar.integration:integration.webhook.token")}: {webhook.Secret}";

                visualTree.Content.MainPanel.AddPrimary(new ControlText() { Text = _ => address, Format = _ => TypeFormatText.Code });
                visualTree.Content.MainPanel.AddPrimary(new ControlText() { Text = _ => token, Format = _ => TypeFormatText.Code });
                visualTree.Content.MainPanel.AddPrimary(new ControlText()
                {
                    Text = _ => "kleenestar.integration:integration.webhook.incoming.help",
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary),
                    Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Three, PropertySpacing.Space.None)
                });
            }

            var name = new ControlFormItemInputText("webhook-name")
            {
                Name = _ => "name",
                Label = _ => "kleenestar.integration:integration.webhook.name",
                Help = _ => "kleenestar.integration:integration.webhook.name.help",
                Required = _ => true
            };
            // the choices are chips with icon and colour, as a class's state and modifier are
            var direction = new ControlFormItemInputSelection("webhook-direction")
            {
                Name = _ => "direction",
                Label = _ => "kleenestar.integration:integration.webhook.direction",
                Required = _ => true,
                StickySelection = _ => true
            };

            direction.Add
            (
                new ControlFormItemInputSelectionItem("outgoing") { Text = _ => Translate("kleenestar.integration:integration.webhook.direction.outgoing"), Icon = _ => new IconArrowRightFromBracket(), Color = _ => TypeColorSelection.Primary },
                new ControlFormItemInputSelectionItem("incoming") { Text = _ => Translate("kleenestar.integration:integration.webhook.direction.incoming"), Icon = _ => new IconArrowRightToBracket(), Color = _ => TypeColorSelection.Info }
            );

            var url = new ControlFormItemInputText("webhook-url")
            {
                Name = _ => "url",
                Label = _ => "kleenestar.integration:integration.webhook.url",
                Help = _ => "kleenestar.integration:integration.webhook.url.help"
            };
            var integration = new ControlFormItemInputSelection("webhook-integration")
            {
                Name = _ => "integration",
                Label = _ => "kleenestar.integration:integration.webhook.integration",
                StickySelection = _ => true
            };

            foreach (var item in IntegrationHub.IntegrationManager.All)
            {
                var key = item.Key;
                var label = Translate(item.Label);

                integration.Add(new ControlFormItemInputSelectionItem(key) { Text = _ => label, Icon = _ => new IconPlug() });
            }

            var secret = new ControlFormItemInputText("webhook-secret")
            {
                Name = _ => "secret",
                Label = _ => "kleenestar.integration:integration.webhook.secret",
                Help = _ => "kleenestar.integration:integration.webhook.secret.help"
            };
            var state = new ControlFormItemInputSelection("webhook-state")
            {
                Name = _ => "state",
                Label = _ => "kleenestar.integration:integration.webhook.state",
                Required = _ => true,
                StickySelection = _ => true
            };

            state.Add
            (
                new ControlFormItemInputSelectionItem("active") { Text = _ => Translate("kleenestar.integration:integration.webhook.state.active"), Icon = _ => ChoiceIcon.State("active"), Color = _ => TypeColorSelection.Success },
                new ControlFormItemInputSelectionItem("disabled") { Text = _ => Translate("kleenestar.integration:integration.webhook.state.disabled"), Icon = _ => ChoiceIcon.State("disabled"), Color = _ => TypeColorSelection.Danger }
            );

            // the form sits on the page and loads and writes through the webhook endpoint, which
            // answers its problems in place; once saved it follows the answer back to the overview
            var form = new ControlDataForm("webhook-form")
            {
                ServiceFactory = _ => DataServiceDescriptor.FormData(CoreHub.GetUri<Api._1_.Webhooks._workspacekey_.Index>()?.BindParameters(keyParameter)?.ToString()),
                ItemId = _ => webhook?.Id.ToString(),
                Mode = _ => (webhook is null ? TypeRestFormMode.Add : TypeRestFormMode.Edit).ToMode(),
                Method = _ => RequestMethod.POST,
                SuccessAction = _ => TypeRestFormSuccess.FollowUri
            };

            form.Add(new PresetHiddenInput("webhook-id") { Name = _ => "id", Value = _ => webhook?.Id.ToString() ?? string.Empty });
            form.Add(name, direction, url, integration, secret, state);

            form.AddPrimaryButton(new ControlFormItemButtonSubmit()
            {
                Text = _ => "kleenestar.integration:integration.webhook.save",
                Icon = _ => new IconSave(),
                Color = _ => new PropertyColorButton(TypeColorButton.Primary)
            });
            visualTree.Content.MainPanel.AddPrimary(form);
        }
    }
}
