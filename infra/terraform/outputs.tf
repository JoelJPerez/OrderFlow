output "app_url" {
  description = "URL pública de la aplicación (SPA y API bajo el mismo origen)."
  value       = "https://${aws_cloudfront_distribution.main.domain_name}"
}

output "cloudfront_distribution_id" {
  description = "Id de la distribución, para invalidar la caché después de publicar el frontend."
  value       = aws_cloudfront_distribution.main.id
}

output "frontend_bucket" {
  description = "Bucket donde se sube el build del frontend (frontend/dist)."
  value       = aws_s3_bucket.frontend.bucket
}

output "ecr_repository_url" {
  description = "Repositorio ECR de la imagen de la API."
  value       = aws_ecr_repository.api.repository_url
}

output "ecs_cluster_name" {
  description = "Cluster ECS."
  value       = aws_ecs_cluster.main.name
}

output "ecs_service_name" {
  description = "Servicio ECS de la API."
  value       = aws_ecs_service.api.name
}

output "api_task_definition_family" {
  description = "Familia de la task definition de la API."
  value       = aws_ecs_task_definition.api.family
}

output "migrator_task_definition_family" {
  description = "Familia de la task definition de migraciones (aws ecs run-task)."
  value       = aws_ecs_task_definition.migrator.family
}

output "task_subnet_ids" {
  description = "Subredes para ejecutar la tarea de migraciones."
  value       = local.task_subnet_ids
}

output "task_security_group_id" {
  description = "Security group para ejecutar la tarea de migraciones."
  value       = aws_security_group.api.id
}

output "task_assign_public_ip" {
  description = "ENABLED si las tareas necesitan IP pública (sin NAT Gateway)."
  value       = local.task_assign_public_ip ? "ENABLED" : "DISABLED"
}

output "alb_dns_name" {
  description = "DNS del ALB (solo responde a CloudFront)."
  value       = aws_lb.api.dns_name
}

output "postgres_endpoint" {
  description = "Endpoint privado de RDS PostgreSQL."
  value       = aws_db_instance.postgres.endpoint
}

output "sqlserver_endpoint" {
  description = "Endpoint privado de RDS SQL Server (reporting)."
  value       = aws_db_instance.sqlserver.endpoint
}

output "secret_arns" {
  description = "ARNs de los secretos en Secrets Manager (cadenas de conexión y secreto JWT)."
  value       = { for key, secret in aws_secretsmanager_secret.app : key => secret.arn }
}

output "github_deploy_role_arn" {
  description = "Rol que asume el workflow de despliegue (secret AWS_DEPLOY_ROLE_ARN en GitHub)."
  value       = aws_iam_role.github_deploy.arn
}
