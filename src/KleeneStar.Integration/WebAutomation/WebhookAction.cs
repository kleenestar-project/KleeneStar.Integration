using KleeneStar.Automation.WebAutomation;
using KleeneStar.Core;
using KleeneStar.Core.WebManager;
using KleeneStar.Core.WebParameter;
using KleeneStar.Core.WebPermission;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Integration.WebIntegration;
using KleeneStar.Integration.WebManager;
using KleeneStar.Model.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Integration.WebAutomation
{
    /// <summary>
    /// <c>webhook &lt;name&gt;</c> - posts the object and the event to an outgoing webhook of the
    /// rule's workspace.
    /// </summary>
    /// <remarks>
    /// The delivery id is the job's creation key for the line, so a retried or resumed job
    /// delivers under the same id and the receiver can discard the repeat; a receiver that
    /// does not answer with a success status fails the line, and the job retries it.
    /// </remarks>
    public sealed class WebhookAction : IAutomationAction
    {
        /// <summary>
        /// Gets the key a script line starts with.
        /// </summary>
        public string Key => "webhook";

        /// <summary>
        /// Gets the i18n key of the line's syntax, shown as help beside the script.
        /// </summary>
        public string Syntax => "kleenestar.integration:automation.action.webhook";

        /// <summary>
        /// Gets how the action presents itself in the graphical rule editor.
        /// </summary>
        public AutomationActionForm Form => _form.Value;

        /// <summary>
        /// Returns the outgoing webhooks of the workspace a rule is edited in.
        /// </summary>
        /// <param name="context">The workspace.</param>
        /// <returns>The webhooks, by name.</returns>
        private static IEnumerable<(string Value, string Text)> Webhooks(AutomationFormContext context)
        {
            return context.Workspace is null
                ? []
                : IntegrationHub.WebhookManager.GetWebhooks(context.Workspace.Id)
                    .Where(x => x.Direction == WebhookDirection.Outgoing)
                    .Select(x => x.Name)
                    .Order(StringComparer.CurrentCultureIgnoreCase)
                    .Select(x => (x, x));
        }

        /// <summary>
        /// The form, built once: it holds no state of a request.
        /// </summary>
        private static readonly Lazy<AutomationActionForm> _form = new(() =>
        {
            var (compose, decompose) = AutomationActionForm.Pattern("{name}");
            return new AutomationActionForm
            {
                Label = "kleenestar.integration:automation.action.webhook.label",
                Description = "kleenestar.integration:automation.action.webhook.description",
                Summary = "kleenestar.integration:automation.action.webhook.summary",
                Category = AutomationActionCategories.Integration,
                Icon = new IconPlug(),
                Parameters =
                [
                    new AutomationActionParameter { Name = "name", Label = "kleenestar.integration:automation.action.webhook.name", Kind = AutomationParameterKind.Select, Required = true, Options = Webhooks }
                ],
                Compose = compose,
                Decompose = decompose
            };
        });

        /// <summary>
        /// Validates an argument against the class the rule is narrowed to.
        /// </summary>
        /// <param name="argument">The argument.</param>
        /// <param name="class">The class, or <see langword="null"/> when the rule applies to every
        /// class of its workspace.</param>
        /// <returns><see langword="null"/> when the argument is valid, else what is wrong with it.</returns>
        public string Validate(string argument, Class @class)
        {
            return string.IsNullOrWhiteSpace(argument) ? "name the webhook to call." : null;
        }

        /// <summary>
        /// Validates an argument against the workspace and the class of the rule - for an action
        /// whose argument names something a workspace owns, such as a webhook.
        /// </summary>
        /// <param name="argument">The argument.</param>
        /// <param name="class">The class, or <see langword="null"/>.</param>
        /// <param name="workspaceId">The rule's workspace.</param>
        /// <returns><see langword="null"/> when the argument is valid, else what is wrong with it.</returns>
        public string Validate(string argument, Class @class, Guid workspaceId)
        {
            if (Validate(argument, @class) is { } problem)
            {
                return problem;
            }

            if (workspaceId == Guid.Empty)
            {
                return null;
            }

            return IntegrationHub.WebhookManager.GetWebhook(workspaceId, argument) is { Direction: WebhookDirection.Outgoing }
                ? null
                : $"the workspace has no outgoing webhook '{argument.Trim()}'.";
        }

        /// <summary>
        /// Performs the action.
        /// </summary>
        /// <param name="context">What the action works on.</param>
        /// <param name="argument">The argument.</param>
        public void Execute(AutomationActionContext context, string argument)
        {
            var webhook = IntegrationHub.WebhookManager.GetWebhook(context.Rule.WorkspaceId, argument)
                ?? throw new InvalidOperationException($"The workspace has no webhook '{argument?.Trim()}'.");
            var @object = context.Object;
            var assignee = @object.AssigneeId is Guid assigneeId ? CoreHub.IdentityManager.GetIdentity(assigneeId) : null;
            var deliveryId = context.IdempotencyKey;

            var body = JsonSerializer.SerializeToUtf8Bytes(new
            {
                delivery = deliveryId,
                @event = context.Job?.Trigger,
                rule = new { id = context.Rule.Id, name = context.Rule.Name },
                @object = new
                {
                    id = @object.Id,
                    key = @object.Key,
                    summary = @object.Summary,
                    workspace = CoreHub.WorkspaceManager.GetWorkspace(@object.WorkspaceId)?.Key,
                    @class = CoreHub.ClassManager.GetClass(@object.ClassId)?.Name,
                    assignee = assignee?.UserName,
                    updated = @object.Updated
                },
                sent = DateTime.UtcNow
            });

            IntegrationHub.WebhookManager.Deliver(webhook, body, deliveryId);
        }
    }
}
