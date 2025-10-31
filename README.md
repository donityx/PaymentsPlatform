Sistema de Gestión de Transferencias con Evaluación de Riesgo
Descripción
Plataforma financiera que permite crear y consultar transferencias. Cada operación es evaluada automáticamente por un microservicio que aplica reglas de negocio para aceptar o rechazar pagos
Características
 API REST para gestión de pagos
 Evaluación de riesgo automática en tiempo real
 Comunicación asíncrona con Kafka
 Arquitectura de microservicios desacoplados
 Documentación interactiva con Swagger
 Completamente dockerizado
Requisitos Previos
 Docker Desktop instalado y corriendo
 Puertos disponibles: 5000, 1433, 9092 
Levantar los Servicios
  docker-compose up --build 
Swagger UI (Documentación Interactiva):
 http://localhost:5000/swagger/index.html
  POST /api/payments - Crear un pago
  GET /api/payments/{externalOperationId} - Consultar estado
http://localhost:5000

Request Body:
json{
  "customerId": "cfe8b150-2f84-4a1a-bdf4-923b20e34973",
  "serviceProviderId": "5fa3ab5c-645f-4cd5-b29e-5c5c116d7ea4",
  "paymentMethodId": 2,
  "amount": 150.00
}

Ver todos los pagos
 docker exec -it sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "DonyBatman@2025" -C -Q "USE PaymentsDB; SELECT ExternalOperationId, CustomerId, Amount, Status FROM Payments ORDER BY CreatedAt DESC"
 SQL Server bd y credenciales
  Server=sqlserver,1433
  Database=PaymentsDB
  User Id=sa
  Password=DonyBatman@2025
  
 si errores reiniciar
  docker-compose down
  docker-compose up --build
 
 
  
 