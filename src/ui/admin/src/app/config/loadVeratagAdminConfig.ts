export type VeratagAdminPage = 'general' | 'disclosures' | 'synchronization' | 'settings'

export type VeratagAdminConfig = {
  channelDashboardUrl: string
  currentUserDisplayName: string
  currentPage: VeratagAdminPage
  formIcons: {
    selectChevron: string
    server: string
    userRound: string
  }
  /** Base URL for `assets/icons/` — append a relative path, e.g. `l/ban.svg`. */
  iconsBaseUrl: string
  restApiBaseUrl: string
  authHeaderName: string
  authHeaderValue: string
  assetBaseUrl: string
  cmsDisplayName: string
  integrationKind: string
  integrationKindTitle: string
  userLanguage: string
  settingsPageUrl: string
  statusIcons: {
    failure: string
    success: string
  }
  wordmarkUrl: string
}

declare global {
  interface Window {
    veratagAdminConfig?: unknown
  }
}

export class AdminConfigurationError extends Error {}

export function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function record(value: unknown): Record<string, unknown> {
  if (!isRecord(value)) throw new AdminConfigurationError('Invalid admin configuration object.')
  return value
}

function string(value: unknown, key: string): string {
  if (typeof value !== 'string' || value.trim() === '')
    throw new AdminConfigurationError(`Invalid admin configuration: ${key}.`)
  return value
}

function url(value: unknown, key: string, local = true): string {
  const text = string(value, key)
  if (!URL.canParse(text)) throw new AdminConfigurationError(`Invalid URL: ${key}.`)
  const parsed = new URL(text)
  if (
    !['http:', 'https:'].includes(parsed.protocol) ||
    parsed.username !== '' ||
    parsed.password !== '' ||
    (local && parsed.origin !== window.location.origin)
  ) {
    throw new AdminConfigurationError(`Unsafe URL: ${key}.`)
  }
  return text
}

export function loadVeratagAdminConfig(): VeratagAdminConfig {
  const c = record(window.veratagAdminConfig)
  const page = c.currentPage
  if (
    page !== 'general' &&
    page !== 'disclosures' &&
    page !== 'synchronization' &&
    page !== 'settings'
  )
    throw new AdminConfigurationError('Invalid admin page.')
  const api = url(c.restApiBaseUrl, 'restApiBaseUrl')
  if (!api.endsWith('/veratag/v1/admin/'))
    throw new AdminConfigurationError('Invalid admin API path.')
  const form = record(c.formIcons)
  const status = record(c.statusIcons)
  const authHeaderName = string(c.authHeaderName, 'authHeaderName')
  if (!/^[!#$%&'*+.^_`|~0-9A-Za-z-]+$/.test(authHeaderName))
    throw new AdminConfigurationError('Invalid authentication header.')
  return {
    currentPage: page,
    channelDashboardUrl:
      c.channelDashboardUrl === '' ? '' : url(c.channelDashboardUrl, 'channelDashboardUrl', false),
    currentUserDisplayName: string(c.currentUserDisplayName, 'currentUserDisplayName'),
    restApiBaseUrl: api,
    authHeaderName,
    authHeaderValue: string(c.authHeaderValue, 'authHeaderValue'),
    assetBaseUrl: url(c.assetBaseUrl, 'assetBaseUrl'),
    iconsBaseUrl: url(c.iconsBaseUrl, 'iconsBaseUrl'),
    settingsPageUrl: url(c.settingsPageUrl, 'settingsPageUrl'),
    wordmarkUrl: url(c.wordmarkUrl, 'wordmarkUrl'),
    cmsDisplayName: string(c.cmsDisplayName, 'cmsDisplayName'),
    integrationKind: string(c.integrationKind, 'integrationKind'),
    integrationKindTitle: string(c.integrationKindTitle, 'integrationKindTitle'),
    userLanguage: string(c.userLanguage, 'userLanguage'),
    statusIcons: {
      success: url(status.success, 'success'),
      failure: url(status.failure, 'failure'),
    },
    formIcons: {
      selectChevron: url(form.selectChevron, 'selectChevron'),
      server: url(form.server, 'server'),
      userRound: url(form.userRound, 'userRound'),
    },
  }
}
