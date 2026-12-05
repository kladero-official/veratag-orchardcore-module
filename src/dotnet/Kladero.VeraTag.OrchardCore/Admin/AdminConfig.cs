namespace Kladero.VeraTag.OrchardCore.Admin;

public sealed record AdminConfig(string CurrentPage, string RestApiBaseUrl, string AuthHeaderName, string AuthHeaderValue, string ChannelDashboardUrl, string SettingsPageUrl, string IconsBaseUrl, string AssetBaseUrl, AdminStatusIcons StatusIcons, AdminFormIcons FormIcons, string CurrentUserDisplayName, string WordmarkUrl, string CmsDisplayName, string IntegrationKind, string IntegrationKindTitle, string UserLanguage);
