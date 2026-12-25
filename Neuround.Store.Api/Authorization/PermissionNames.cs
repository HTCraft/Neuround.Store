namespace Neuround.Store.Api.Authorization;

public static class PermissionNames
{
    public const string AccountRead = "Account.Read";
    public const string AccountUpdate = "Account.Update";
    public const string AccountChangePassword = "Account.ChangePassword";

    public const string UsersRead = "Users.Read";
    public const string UsersBlock = "Users.Block";
    public const string UsersUnblock = "Users.Unblock";
    public const string UsersManageRoles = "Users.ManageRoles";

    public const string ContentRead = "Content.Read";
    public const string ContentModerate = "Content.Moderate";

    public const string SupportRead = "Support.Read";
    public const string SupportUpdate = "Support.Update";

    public const string OperationsRead = "Operations.Read";
    public const string OperationsExecute = "Operations.Execute";

    public const string WorkflowsRead = "Workflows.Read";
    public const string WorkflowsCreate = "Workflows.Create";
    public const string WorkflowsUpdate = "Workflows.Update";

    public const string FinanceRead = "Finance.Read";
    public const string FinanceCreate = "Finance.Create";
    public const string FinanceUpdate = "Finance.Update";

    public const string AuditLogsRead = "AuditLogs.Read";
}