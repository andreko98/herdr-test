# HerdrTest

Projeto experimental para validar o funcionamento e a colaboração de múltiplos agentes de IA utilizando Herdr.

## Objetivos

- Validar a comunicação e coordenação entre cinco agentes.
- Testar divisão de tarefas, implementação e revisão de código.
- Avaliar qualidade, consistência e autonomia dos agentes.
- Aplicar boas práticas de engenharia de software.

## Stack

- .NET 10
- ASP.NET Core Web API
- Controllers
- xUnit

## Estrutura

- `src/HerdrTest.Api`: aplicação Web API.
- `tests/HerdrTest.Tests`: testes automatizados.

## Executar

```powershell
dotnet restore
dotnet build
dotnet test
dotnet run --project src/HerdrTest.Api
```

## Reserva de salas

A API oferece reservas em memória para salas e horarios.

### Endpoints

| Metodo | Rota | Descricao |
|---|---|---|
| `GET` | `/api/rooms` | Lista as salas |
| `GET` | `/api/rooms/{id}` | Busca uma sala |
| `POST` | `/api/rooms` | Cria uma sala |
| `GET` | `/api/bookings?roomId={id}` | Lista reservas, opcionalmente filtradas por sala |
| `GET` | `/api/bookings/{id}` | Busca uma reserva |
| `POST` | `/api/bookings` | Cria uma reserva |
| `DELETE` | `/api/bookings/{id}` | Cancela uma reserva |

Exemplo de criacao de sala:

```json
POST /api/rooms
{ "name": "Sala Azul", "capacity": 8 }
```

Exemplo de criacao de reserva:

```json
POST /api/bookings
{
  "roomId": "00000000-0000-0000-0000-000000000001",
  "title": "Planejamento",
  "attendees": 5,
  "startsAt": "2026-12-05T09:00:00Z",
  "endsAt": "2026-12-05T10:00:00Z"
}
```

Exemplo de resposta:

```json
{
  "id": "00000000-0000-0000-0000-000000000002",
  "roomId": "00000000-0000-0000-0000-000000000001",
  "title": "Planejamento",
  "attendees": 5,
  "startsAt": "2026-12-05T09:00:00Z",
  "endsAt": "2026-12-05T10:00:00Z",
  "status": "Active"
}
```

Regras principais:

- Nome da sala obrigatorio, ate 100 caracteres; capacidade entre 1 e 500.
- Titulo da reserva obrigatorio, ate 200 caracteres.
- Reserva deve comecar no futuro e terminar depois do inicio.
- Duracao maxima: 8 horas.
- Participantes nao podem exceder a capacidade da sala.
- Reservas nao podem se sobrepor na mesma sala; cancelamentos tornam o horario disponivel.
- Cancelar uma reserva ja cancelada e idempotente.

Codigos de erro:

- `400`: dados invalidos.
- `404`: sala ou reserva inexistente.
- `409`: nome duplicado ou reserva sobreposta.
- `422`: regra de negocio, como participantes acima da capacidade ou inicio no passado.
- Respostas de erro usam `application/problem+json`.

Os dados sao mantidos somente em memoria e sao perdidos quando a aplicacao reinicia.

## Testes

Os testes unitarios e de integracao usam xUnit:

```powershell
dotnet test HerdrTest.slnx
```
## Pendências (ToDo)

- [ ] Limitar requisições com o rate limiter nativo do ASP.NET Core (`AddRateLimiter`), antes de expor a API: hoje é possível criar salas e reservas sem limite e esgotar a memória.
- [ ] Paginar `GET /api/rooms` e `GET /api/bookings`.
