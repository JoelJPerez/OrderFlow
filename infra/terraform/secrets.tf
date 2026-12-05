# Contraseñas generadas aquí y guardadas en Secrets Manager; ECS las inyecta como variables de
# entorno al arrancar cada tarea, así que nunca aparecen en la task definition ni en la imagen.
# Quedan en el estado de Terraform: por eso el estado debe vivir cifrado (backend S3).

resource "random_password" "postgres" {
  length  = 32
  special = false
}

resource "random_password" "sqlserver" {
  length           = 32
  special          = true
  override_special = "-_"
  min_upper        = 2
  min_lower        = 2
  min_numeric      = 2
  min_special      = 2
}

resource "random_password" "jwt" {
  length  = 64
  special = false
}

# Cabecera secreta que CloudFront agrega al ir al ALB: el ALB rechaza lo que no la trae
resource "random_password" "origin_verify" {
  length  = 40
  special = false
}

locals {
  postgres_connection_string = join(";", [
    "Host=${aws_db_instance.postgres.address}",
    "Port=${aws_db_instance.postgres.port}",
    "Database=${aws_db_instance.postgres.db_name}",
    "Username=${aws_db_instance.postgres.username}",
    "Password=${random_password.postgres.result}",
    "SSL Mode=Require",
  ])

  reporting_connection_string = join(";", [
    "Server=${aws_db_instance.sqlserver.address},${aws_db_instance.sqlserver.port}",
    "Database=orderflow_reporting",
    "User Id=${aws_db_instance.sqlserver.username}",
    "Password=${random_password.sqlserver.result}",
    "Encrypt=True",
    "TrustServerCertificate=True",
    "Application Name=OrderFlow.API",
  ])

  app_secrets = {
    "postgres-connection"  = local.postgres_connection_string
    "reporting-connection" = local.reporting_connection_string
    "jwt-secret"           = random_password.jwt.result
  }
}

resource "aws_secretsmanager_secret" "app" {
  for_each = local.app_secrets

  name                    = "${local.name}/${each.key}"
  description             = "OrderFlow ${var.environment}: ${each.key}"
  recovery_window_in_days = var.deletion_protection ? 7 : 0
}

resource "aws_secretsmanager_secret_version" "app" {
  for_each = local.app_secrets

  secret_id     = aws_secretsmanager_secret.app[each.key].id
  secret_string = each.value
}
