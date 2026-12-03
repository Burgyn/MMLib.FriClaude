// Jedna user-assigned managed identity pre všetky aplikácie prostredia (id-zrnko-<env>).
// Aplikácie sa ňou autentifikujú voči ACR, SQL, Service Bus aj Storage — žiadne heslá ani kľúče.

param location string
param tags object
param name string

resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: name
  location: location
  tags: tags
}

output id string = identity.id
output name string = identity.name
output principalId string = identity.properties.principalId
output clientId string = identity.properties.clientId
