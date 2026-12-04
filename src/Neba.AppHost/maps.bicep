@description('Name of the Azure Maps account.')
param mapsAccountName string = 'neba-maps'

@description('Name of the existing Key Vault to write the Maps subscription key into.')
param keyVaultName string

@description('Unused: Azure Maps accounts are global. Declared because Aspire passes a location parameter to every Bicep module by convention.')
param location string = resourceGroup().location

@description('Principal id of the api managed identity, which looks addresses up.')
param apiPrincipalId string

// Azure Maps Data Read and Batch Role. The search-only role is refused for geocode:batch (tested 2026-12-03): the
// batch call needs services/batch/action. This is the smallest built-in role with it, and it cannot write or delete.
var dataReadAndBatchRoleId = 'd6470a16-71bd-43ab-86b3-6f3a73f4e787'

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

// Azure Maps accounts are a global (non-regional) resource.
resource mapsAccount 'Microsoft.Maps/accounts@2023-06-01' = {
  name: mapsAccountName
  location: 'global'
  sku: {
    name: 'G2'
  }
  kind: 'Gen2'
}

// Written directly here, rather than seeded from cd.yml like the other Key Vault secrets,
// because the subscription key only exists once the account itself has been provisioned.
resource mapsSubscriptionKeySecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'AzureMaps--SubscriptionKey'
  properties: {
    value: mapsAccount.listKeys().primaryKey
  }
}

resource apiMapsRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: mapsAccount
  name: guid(mapsAccount.id, apiPrincipalId, dataReadAndBatchRoleId)
  properties: {
    principalId: apiPrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', dataReadAndBatchRoleId)
  }
}

output mapsAccountUniqueId string = mapsAccount.properties.uniqueId
