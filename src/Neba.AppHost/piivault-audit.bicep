@description('Name of the existing Key Vault whose use is logged.')
param keyVaultName string

@description('Resource id of the Log Analytics workspace that receives the audit events.')
param workspaceId string

@description('Aspire passes this to every Bicep module, so the deploy fails without it. A diagnostic setting has no region of its own.')
param location string = resourceGroup().location

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

// Records every read of a secret and every wrap and unwrap, with the caller (docs/adr/0011).
// How long the events are kept is the workspace's setting.
resource audit 'Microsoft.Insights/diagnosticSettings@2021-05-01-preview' = {
  scope: keyVault
  name: 'audit'
  properties: {
    workspaceId: workspaceId
    logs: [
      {
        category: 'AuditEvent'
        enabled: true
      }
    ]
  }
}

// Uses the parameter, so analyzers do not report it as unused.
output deploymentLocation string = location
