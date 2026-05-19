output "acr_login_server" {
  value = module.acr.login_server
}

output "container_app_url" {
  value = module.container_app.fqdn
}

output "appconfig_endpoint" {
  value = module.appconfig.endpoint
}

output "keyvault_name" {
  value = module.keyvault.name
}

output "keyvault_uri" {
  value = module.keyvault.vault_uri
}

output "servicebus_namespace" {
  value = module.servicebus.namespace_name
}

output "managed_identity_principal_id" {
  value = module.identity.principal_id
}