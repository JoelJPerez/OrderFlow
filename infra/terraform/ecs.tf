resource "aws_ecs_cluster" "main" {
  name = local.name

  setting {
    name  = "containerInsights"
    value = "enabled"
  }
}

resource "aws_cloudwatch_log_group" "api" {
  name              = "/ecs/${local.name}/api"
  retention_in_days = var.log_retention_days
}

resource "aws_cloudwatch_log_group" "migrator" {
  name              = "/ecs/${local.name}/migrator"
  retention_in_days = var.log_retention_days
}

locals {
  api_image = "${aws_ecr_repository.api.repository_url}:${var.api_image_tag}"

  # Configuración no secreta; la imagen ya fija ASPNETCORE_ENVIRONMENT=Production
  api_environment = [
    { name = "ForwardedHeaders__Enabled", value = "true" },
    # CloudFront agrega la IP del cliente y el ALB la de CloudFront: dos saltos
    { name = "ForwardedHeaders__ForwardLimit", value = "2" },
    { name = "Jwt__Issuer", value = "OrderFlow.API" },
    { name = "Jwt__Audience", value = "OrderFlow.Client" },
  ]

  # ECS lee los secretos al arrancar la tarea (con el rol de ejecución) y los expone como variables
  api_secrets = [
    { name = "ConnectionStrings__DefaultConnection", valueFrom = aws_secretsmanager_secret.app["postgres-connection"].arn },
    { name = "ConnectionStrings__Reporting", valueFrom = aws_secretsmanager_secret.app["reporting-connection"].arn },
    { name = "Jwt__Secret", valueFrom = aws_secretsmanager_secret.app["jwt-secret"].arn },
  ]
}

# ---------------------------------------------------------------------------
# API
# ---------------------------------------------------------------------------

resource "aws_ecs_task_definition" "api" {
  family                   = "${local.name}-api"
  requires_compatibilities = ["FARGATE"]
  network_mode             = "awsvpc"
  cpu                      = var.api_cpu
  memory                   = var.api_memory
  execution_role_arn       = aws_iam_role.ecs_execution.arn
  task_role_arn            = aws_iam_role.api_task.arn

  runtime_platform {
    operating_system_family = "LINUX"
    cpu_architecture        = "X86_64"
  }

  container_definitions = jsonencode([{
    name                   = "api"
    image                  = local.api_image
    essential              = true
    readonlyRootFilesystem = true
    portMappings           = [{ containerPort = 8080, protocol = "tcp" }]
    environment            = local.api_environment
    secrets                = local.api_secrets

    logConfiguration = {
      logDriver = "awslogs"
      options = {
        awslogs-group         = aws_cloudwatch_log_group.api.name
        awslogs-region        = var.aws_region
        awslogs-stream-prefix = "api"
      }
    }
  }])
}

resource "aws_ecs_service" "api" {
  name            = "api"
  cluster         = aws_ecs_cluster.main.id
  task_definition = aws_ecs_task_definition.api.arn
  desired_count   = var.api_desired_count
  launch_type     = "FARGATE"

  # Si las tareas nuevas no pasan el health check, ECS vuelve a la versión anterior
  deployment_circuit_breaker {
    enable   = true
    rollback = true
  }
  deployment_minimum_healthy_percent = 100
  deployment_maximum_percent         = 200
  health_check_grace_period_seconds  = 30

  network_configuration {
    subnets          = local.task_subnet_ids
    security_groups  = [aws_security_group.api.id]
    assign_public_ip = local.task_assign_public_ip
  }

  load_balancer {
    target_group_arn = aws_lb_target_group.api.arn
    container_name   = "api"
    container_port   = 8080
  }

  # El workflow de despliegue registra revisiones nuevas de la task definition (imagen por SHA);
  # Terraform no debe volver a la revisión que conoce en el siguiente apply.
  lifecycle {
    ignore_changes = [task_definition]
  }

  depends_on = [aws_lb_listener_rule.from_cloudfront]
}

# ---------------------------------------------------------------------------
# Migraciones: misma imagen, comando "migrate". No es un servicio: el pipeline la ejecuta con
# "aws ecs run-task" antes de actualizar el servicio y espera a que termine con código 0.
# ---------------------------------------------------------------------------

resource "aws_ecs_task_definition" "migrator" {
  family                   = "${local.name}-migrator"
  requires_compatibilities = ["FARGATE"]
  network_mode             = "awsvpc"
  cpu                      = 256
  memory                   = 512
  execution_role_arn       = aws_iam_role.ecs_execution.arn
  task_role_arn            = aws_iam_role.api_task.arn

  runtime_platform {
    operating_system_family = "LINUX"
    cpu_architecture        = "X86_64"
  }

  container_definitions = jsonencode([{
    name                   = "migrator"
    image                  = local.api_image
    essential              = true
    readonlyRootFilesystem = true
    command                = var.seed_demo_data ? ["migrate", "--seed"] : ["migrate"]
    environment            = local.api_environment
    secrets                = local.api_secrets

    logConfiguration = {
      logDriver = "awslogs"
      options = {
        awslogs-group         = aws_cloudwatch_log_group.migrator.name
        awslogs-region        = var.aws_region
        awslogs-stream-prefix = "migrator"
      }
    }
  }])
}
