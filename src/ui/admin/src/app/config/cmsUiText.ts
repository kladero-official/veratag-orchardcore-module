export type CmsUiText = Readonly<{
  compatibilityCheckFailed: string
  compatibilityChecking: string
  compatibilityMissing: string
  compatibilityUnable: string
  compatibilityUpdateRequired: string
  contentOverviewSectionL799: string
  contentOverviewSectionL805: string
  latestPullSynchronizationSectionL128: string
  latestPullSynchronizationSectionL135: string
  latestPullSynchronizationSectionL185: string
  latestPushSynchronizationSectionL141: string
  overviewModule: string
  overviewVeratagChannelSectionL20: string
  pullSynchronizationConfigurationSectionL112: string
  pullSynchronizationConfigurationSectionL90: string
  pullSynchronizationConfigurationSectionL97: string
  pushModule: string
  pushSynchronizationConfigurationSectionL81: string
  pushSynchronizationConfigurationSectionL89: string
  removeConnectionButton: string
  removeConnectionDialogTitle: string
  removeConnectionTitle: string
  removePluginConnectionSectionL26: string
  removePluginConnectionSectionL49: string
  removePluginConnectionSectionL55: string
  removePluginConnectionSectionL63: string
  removePluginConnectionSectionL76: string
  removePluginConnectionSectionL78: string
  removePluginConnectionSectionL79: string
  removePluginConnectionSectionL85: string
  removePluginConnectionSectionL86: string
  removeResetKind: string
  renderScriptStatusSectionL74: string
  renderScriptStatusSectionL81: string
  setupRequiredSectionL24: string
  setupRequiredSectionL26: string
  verificationFileConfigurationSectionL124: string
  verificationFileConfigurationSectionL144: string
  verificationFileConfigurationSectionL154: string
  verificationFileConfigurationSectionL170: string
  visitorDisclosureLanguageConfigurationSectionL153: string
  visitorDisclosureLanguageConfigurationSectionL167: string
  welcomeModuleContinues: string
  welcomeToVeratagSectionL16: string
  welcomeToVeratagSectionL20: string
  welcomeToVeratagSectionL22: string
  welcomeToVeratagSectionL25: string
  welcomeToVeratagSectionL31: string
}>

export const cmsUiText = {
  compatibilityCheckFailed: 'Could not check module compatibility.',
  compatibilityChecking: 'Checking module compatibility',
  compatibilityMissing: 'The module compatibility status could not be determined.',
  compatibilityUnable: 'Unable to verify module compatibility',
  compatibilityUpdateRequired: 'This module version is no longer supported. Please update.',
  contentOverviewSectionL799:
    'registered in the local database of the vera[tag] Orchard Core module. These items are kept',
  contentOverviewSectionL805:
    'The local database of the vera[tag] Orchard Core module currently contains',
  latestPullSynchronizationSectionL128:
    'The vera[tag] Orchard Core module regularly retrieves data from the vera[tag] platform (e.g.,',
  latestPullSynchronizationSectionL135:
    'Orchard Core module with the vera[tag] platform. Please configure a Pull Synchronization',
  latestPullSynchronizationSectionL185:
    'The vera[tag] Orchard Core module will perform the next pull synchronization at',
  latestPushSynchronizationSectionL141:
    'Orchard Core module, which updates its local database to keep the synchronized data up to',
  overviewModule: 'the vera[tag] module.',
  overviewVeratagChannelSectionL20:
    'Below are the details registered on the vera[tag] platform for this Orchard Core site running',
  pullSynchronizationConfigurationSectionL112:
    'Orchard Core module will begin synchronizing with the vera[tag] platform at regular intervals',
  pullSynchronizationConfigurationSectionL90:
    'Orchard Core module to securely retrieve the channel’s data from the vera[tag] platform. Once',
  pullSynchronizationConfigurationSectionL97:
    'used by the vera[tag] Orchard Core module to retrieve data from the vera[tag] platform.',
  pushModule: 'module, enabling live updates when channel data changes.',
  pushSynchronizationConfigurationSectionL81:
    'A Push Synchronization API Key is unique to a specific vera[tag] Orchard Core module',
  pushSynchronizationConfigurationSectionL89:
    'The vera[tag] platform pushes data to this Orchard Core site at the following URL and',
  removeConnectionButton: 'Remove module connection',
  removeConnectionDialogTitle: 'Remove module connection?',
  removeConnectionTitle: 'Remove Module Connection to the vera[tag] Platform',
  removePluginConnectionSectionL26:
    'This removes the connection and push synchronization configuration, and permanently deletes all locally stored vera[tag] disclosures and API keys on this Orchard Core site. {resetKind} This cannot be undone. Data on the vera[tag] platform is not deleted, except for its push configuration.',
  removePluginConnectionSectionL49:
    'Successfully removed the connection between this vera[tag] Orchard Core module and the vera[tag] platform, including the push synchronization configuration on the vera[tag] platform.',
  removePluginConnectionSectionL55:
    'The connection was successfully removed from this vera[tag] Orchard Core module, but the vera[tag] platform did not confirm the corresponding removal. No data was removed from the vera[tag] platform. ',
  removePluginConnectionSectionL63:
    'Failed to remove the connection from this vera[tag] Orchard Core module.',
  removePluginConnectionSectionL76:
    'Remove the connection between this vera[tag] Orchard Core module and the vera[tag] platform.',
  removePluginConnectionSectionL78:
    'data, including AI content disclosures and API keys, will be deleted from this Orchard Core',
  removePluginConnectionSectionL79:
    'site, and the vera[tag] Orchard Core module will be reset to its initial state, as if it had',
  removePluginConnectionSectionL85:
    "not delete any data from the vera[tag] platform. It only removes this Orchard Core site's",
  removePluginConnectionSectionL86:
    'local connection and associated data. To reconnect the vera[tag] Orchard Core module,',
  removeResetKind: 'The module will be reset.',
  renderScriptStatusSectionL74:
    'Orchard Core module also stores the vera[tag] render engine locally. The render engine is',
  renderScriptStatusSectionL81: 'vera[tag] Orchard Core module.',
  setupRequiredSectionL24:
    'The vera[tag] Orchard Core module is not fully configured because no API key for connecting',
  setupRequiredSectionL26:
    'Orchard Core site and the vera[tag] platform, follow the setup instructions on the vera[tag]',
  verificationFileConfigurationSectionL124: 'administrative access to the Orchard Core site.',
  verificationFileConfigurationSectionL144:
    'To connect this Orchard Core site to the vera[tag] platform, vera[tag] must verify that',
  verificationFileConfigurationSectionL154:
    'vera[tag] Orchard Core module automatically create the required file under',
  verificationFileConfigurationSectionL170:
    'continue to have administrative access to the Orchard Core site.',
  visitorDisclosureLanguageConfigurationSectionL153:
    "Serves AI content disclosures in your Orchard Core site's",
  visitorDisclosureLanguageConfigurationSectionL167:
    'when the disclosure information is not available in the Orchard Core site’s primary language.',
  welcomeModuleContinues: 'the module continuously synchronizes the AI content disclosures',
  welcomeToVeratagSectionL16:
    'Welcome aboard! The vera[tag] Orchard Core module connects your Orchard Core site to the',
  welcomeToVeratagSectionL20: 'How the vera[tag] Orchard Core Module Works',
  welcomeToVeratagSectionL22:
    'Once you connect the vera[tag] Orchard Core module to the corresponding channel in the',
  welcomeToVeratagSectionL25:
    'vera[tag] Orchard Core module either periodically pulls the latest AI content disclosure data',
  welcomeToVeratagSectionL31:
    'When a visitor requests a page on your site, the vera[tag] Orchard Core module delivers the',
} satisfies CmsUiText

export function interpolateCmsText(
  text: string,
  values: Readonly<{ cms: string; kind: string; Kind: string }>,
): string {
  return text
    .replaceAll('{cms}', values.cms)
    .replaceAll('{kind}', values.kind)
    .replaceAll('{Kind}', values.Kind)
}
