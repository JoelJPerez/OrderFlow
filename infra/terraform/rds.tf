resource "aws_db_subnet_group" "main" {
  name       = local.name
  subnet_ids = aws_subnet.private[*].id
}

# ---------------------------------------------------------------------------
# PostgreSQL: base operacional
# ---------------------------------------------------------------------------

resource "aws_db_instance" "postgres" {
  identifier     = "${local.name}-postgres"
  engine         = "postgres"
  engine_version = var.postgres_engine_version
  instance_class = var.postgres_instance_class

  db_name  = "orderflow"
  username = "orderflow"
  password = random_password.postgres.result
  port     = 5432

  allocated_storage     = var.postgres_allocated_storage
  max_allocated_storage = var.postgres_allocated_storage * 5
  storage_type          = "gp3"
  storage_encrypted     = true

  db_subnet_group_name   = aws_db_subnet_group.main.name
  vpc_security_group_ids = [aws_security_group.databases.id]
  publicly_accessible    = false
  multi_az               = var.postgres_multi_az

  backup_retention_period    = 7
  auto_minor_version_upgrade = true
  deletion_protection        = var.deletion_protection
  skip_final_snapshot        = !var.deletion_protection
  final_snapshot_identifier  = var.deletion_protection ? "${local.name}-postgres-final" : null

  performance_insights_enabled = true
}

# ---------------------------------------------------------------------------
# SQL Server Express: base de reporting (esquema rpt). Express no paga licencia y soporta
# Row-Level Security y SESSION_CONTEXT, que es lo que usa el aislamiento por tenant.
# La base orderflow_reporting la crea la tarea de migraciones.
# ---------------------------------------------------------------------------

resource "aws_db_instance" "sqlserver" {
  identifier     = "${local.name}-sqlserver"
  engine         = "sqlserver-ex"
  instance_class = var.sqlserver_instance_class
  license_model  = "license-included"

  username = "orderflow_admin"
  password = random_password.sqlserver.result
  port     = 1433

  allocated_storage = 20
  storage_type      = "gp3"
  storage_encrypted = true

  db_subnet_group_name   = aws_db_subnet_group.main.name
  vpc_security_group_ids = [aws_security_group.databases.id]
  publicly_accessible    = false

  backup_retention_period    = 7
  auto_minor_version_upgrade = true
  deletion_protection        = var.deletion_protection
  skip_final_snapshot        = !var.deletion_protection
  final_snapshot_identifier  = var.deletion_protection ? "${local.name}-sqlserver-final" : null
}
