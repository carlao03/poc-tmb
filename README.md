# Order Service

Sistema demonstrativo de gestão de pedidos com processamento assíncrono. A API em .NET 8 grava pedidos no PostgreSQL, publica eventos no Azure Service Bus e um worker separado consome as mensagens para atualizar o status do pedido de forma idempotente. O frontend em React/Tailwind permite criar pedidos e acompanhar o fluxo em tempo real.

> **Escopo**: entrega focada em qualidade e clareza. O esqueleto principal está implementado; evoluções sugeridas (Outbox, SignalR, módulo IA) ficam documentadas ao final para continuação.

## Visão geral

- **API (.NET 8 Minimal APIs)**: CRUD mínimo de pedidos, validação, health checks (`/health/live`, `/health/ready`), migrações automáticas e publicação no Service Bus com `CorrelationId` = `OrderId` e `EventType = OrderCreated`.
- **Worker (.NET 8 BackgroundService)**: consumo idempotente, sequência obrigatória `Pendente → Processando → Finalizado`, atraso artificial de 5 segundos, tratamento de dead-letter.
- **Frontend (React + Vite + TailwindCSS)**: criação de pedidos, tabela responsiva, detalhes com histórico e feedback visual dos status.
- **Infraestrutura (Docker Compose)**: API, worker, frontend (build estático), PostgreSQL e PgAdmin com health checks e variáveis centralizadas em `.env`.
- **Diferencial**: histórico de status completo por pedido.

## Pré-requisitos

- Git
- Docker Desktop (ou Docker Engine + Compose v2)
- [.NET SDK 8.0](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/) (somente se for executar o frontend fora do Docker)
- Azure Service Bus com uma fila chamada `orders` (pode ser uma namespace de teste).

## Configuração rápida (Docker Desktop)

1. **Clonar o projeto**
   ```powershell
   git clone <url-do-repositorio>
   cd POC_TMB
   ```

2. **Copiar o arquivo de exemplo de ambiente**
   ```powershell
   copy .env.example .env
   ```
   Em seguida ajuste os valores conforme seu ambiente (principalmente `SERVICEBUS_CONNECTION`).
   > O worker depende do Service Bus. Caso queira testar sem mensageria, deixe a connection string vazia e suba apenas API/frontend para validar o fluxo síncrono.

3. **Subir a stack completa**
   ```powershell
   docker compose --env-file .env up -d --build
   ```
   Esse comando compila os projetos, aplica as migrações e inicializa todos os serviços.

4. **Verificar saúde dos serviços**
   ```powershell
   docker compose ps
   curl.exe http://localhost:8080/health/ready
   docker compose logs worker --tail=20
   ```
   - API: http://localhost:8080
   - Frontend: http://localhost:5173
   - PgAdmin: http://localhost:5050

5. **Testar o fluxo**
   - Abrir `http://localhost:5173`, criar um pedido e observar a mudança de status após alguns segundos.
   - Conferir os pedidos via API:
     ```powershell
     curl.exe http://localhost:8080/orders | ConvertFrom-Json | Format-Table id,clientName,status
     ```
   - Checar pedidos processados pelo worker:
     ```powershell
     docker compose logs worker --tail=100
     ```

6. **Conectar-se ao banco via PgAdmin**
   1. Acesse `http://localhost:5050` com as credenciais definidas em `.env`.
   2. Clique com o botão direito em *Servers* → *Register* → *Server*.
   3. Aba *General*: dê um nome (ex.: `Orders Local`).
   4. Aba *Connection*:
      - Host: `postgres`
      - Port: `5432`
      - Maintenance DB: `orders`
      - Username: `postgres`
      - Password: `postgres`
   5. Salve e navegue até `Databases > orders > Schemas > public > Tables` para inspecionar `orders` e `order_status_history`.

7. **Encerrar os serviços**
   ```powershell
   docker compose down
   ```

## Execução sem Docker (modo desenvolvedor)

1. **PostgreSQL local**
   ```powershell
   docker run --rm -p 5432:5432 -e POSTGRES_PASSWORD=postgres -e POSTGRES_USER=postgres -e POSTGRES_DB=orders postgres:16-alpine
   ```
2. **API**
   ```powershell
   dotnet run --project OrderService.Api --launch-profile http
   ```
3. **Worker**
   ```powershell
   dotnet run --project OrderService.Worker
   ```
4. **Frontend**
   ```powershell
   cd frontend
   npm install
   npm run dev
   ```
   > Se o backend estiver fora de `http://localhost:8080`, defina `VITE_API_URL` no arquivo `frontend/.env` (baseie-se em `frontend/.env.example`, se existir).

## Endpoints principais

| Método | Caminho          | Descrição                                                   |
|--------|------------------|-------------------------------------------------------------|
| POST   | `/orders`        | Cria pedido, persiste no PostgreSQL e publica no Service Bus |
| GET    | `/orders`        | Lista pedidos ordenados por data de criação                 |
| GET    | `/orders/{id}`   | Retorna detalhes + histórico de status                      |
| GET    | `/health/live`   | Verificação de liveness (processo em execução)              |
| GET    | `/health/ready`  | Readiness: banco e fila saudáveis                           |

## Estrutura do repositório

```
OrderService.Api/                 # API REST + mensageria + health checks
OrderService.Worker/              # Worker que consome a fila e atualiza status
OrderService.Infrastructure/      # EF Core, DbContext e migrations
OrderService.Shared/              # Modelos de domínio e contratos compartilhados
frontend/                         # Aplicação React + Tailwind (Vite)
docker-compose.yml                # Orquestração dos serviços
.env                              # Configurações de ambiente (Docker Compose)
```

## Verificações úteis

- **Build completo**
  ```powershell
  dotnet build
  npm --prefix frontend run build
  ```
- **Migrations**
  ```powershell
  dotnet ef migrations list --project OrderService.Infrastructure --startup-project OrderService.Api
  ```
- **Consultas rápidas no banco**
  ```powershell
  docker compose exec postgres psql -U postgres -d orders -c "select * from orders order by \"CreatedAt\" desc;"
  docker compose exec postgres psql -U postgres -d orders -c "select * from order_status_history order by \"ChangedAt\" desc;"
  ```

## Próximos passos sugeridos

1. **Outbox Pattern** para consistência entre transações e mensageria.
2. **SignalR/WebSockets** para atualizações em tempo real na UI.
3. **Tracing distribuído** com OpenTelemetry + Application Insights/Jaeger.
4. **Testcontainers** e testes de integração automatizados.
5. **Módulo IA/Analytics** usando LLM para responder perguntas sobre pedidos.

## Notas finais

- O código já está organizado para evoluir para uma arquitetura em camadas/DDD caso necessário.
- O worker trata reentregas (idempotência) para evitar inconsistências.
- O frontend foi propositalmente enxuto, mas estruturado para receber estado global, roteamento ou websockets.
- Todos os comandos foram verificados em Windows PowerShell (Docker Desktop). Ajuste a sintaxe conforme seu shell preferido.
