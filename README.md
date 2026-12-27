# MyHotels

Trabalho prático de Programação Web 2026/2027: plataforma para uma cadeia de hotéis e aparthotéis.

- [Relatório (PDF)](docs/Relatorio_MyHotels.pdf) · [Word](docs/Relatorio_MyHotels.docx), com as regras de negócio e as credenciais
- [Modelo Entidade-Relacionamento completo (PDF)](docs/MER_MyHotels.pdf)
- [Identificação do grupo e dados de acesso](docs/Identificacao_DiogoRibeiroCosta2024143983_RodrigoCravoPereira2024117439.pdf)
- [Modelo Entidade-Relacionamento](docs/MER.md)

## Arquitetura

| Projeto | Função |
|---------|--------|
| `MyHotels.Domain` | Entidades, regras de estado das reservas, perfis |
| `MyHotels.Infrastructure` | EF Core, Identity, LocalDB, migrations, seed (`Inicializacao`), `RegrasReservas` |
| `MyHotels.RCLAPI` | RCL: DTOs, interfaces, serviços HTTP, sessão, carrinho e favoritos |
| `MyHotels.RCLComum` | RCL: layout (`AppShell`), frisos, `ImagemApi`, CSS único e imagens |
| `MyHotels.RCLProdutos` | RCL: página inicial (oferta), detalhe do alojamento e favoritos |
| `MyHotels.RCLCompras` | RCL: reserva/carrinho, login, registo, logout e histórico |
| `MyHotels.Frontend` | Host Blazor Web do frontend (consome a API) |
| `MyHotels.Maui` | Host Blazor Hybrid do mesmo frontend (Windows/Android/iOS/macOS) |
| `MyHotels.Admin` | Gestão de Hotéis (acesso direto à BD) |
| `MyHotels.Api` | API REST + Swagger + JWT |

A Gestão e a API usam a **mesma** base de dados LocalDB `MyHotels`. O frontend fala **só** com a API (JWT).

**Autenticação do frontend** (como na Ficha 8): a API assina os tokens com **RS256** (par de chaves RSA
criado no primeiro arranque em `src/MyHotels.Api/Chaves/`, fora do Git) e devolve um token de acesso de
5 minutos e um **refresh token** de 7 dias, de uso único, guardado só como resumo SHA-256. O frontend renova
a sessão sozinho quando recebe 401. Na **Web** (padrão BFF) os tokens ficam na memória do servidor do
frontend e o browser só tem um cookie HttpOnly; no **MAUI** ficam no `SecureStorage`.

## Requisitos

- Visual Studio 2022 com as workloads ASP.NET e .NET MAUI
- .NET 8 e SQL Server LocalDB

## Credenciais de demonstração (seed)

| Perfil | Email | Password | Situação |
|--------|-------|----------|----------|
| Administrador | `admin@myhotels.local` | `Admin#2026!` | ativo |
| Funcionário | `funcionario@myhotels.local` | `Staff#2026!` | ativo |
| Funcionário | `funcionario.inativo@myhotels.local` | `Staff#2026!` | inativo |
| Cliente | `cliente@myhotels.local` | `Cliente#2026!` | ativo, com reservas |
| Cliente | `joao@myhotels.local` | `Cliente#2026!` | ativo, com reservas |
| Cliente | `maria.pendente@myhotels.local` | `Cliente#2026!` | pendente |
| Cliente | `rui.inativo@myhotels.local` | `Cliente#2026!` | inativo |

## Executar

1. Abrir `MyHotels.slnx`.
2. Arrancar em simultâneo `MyHotels.Api`, `MyHotels.Admin` e `MyHotels.Frontend` (perfil https).
   O arranque da API/Gestão aplica as migrations e o seed. Em alternativa:
   ```powershell
   dotnet ef database update --project src\MyHotels.Infrastructure --startup-project src\MyHotels.Api
   ```
3. Endereços: API/Swagger `https://localhost:7280/swagger`, Gestão `https://localhost:7114`,
   frontend `https://localhost:7275`.
4. **Dev Tunnel** (outro dispositivo, emulador Android/iOS): no Visual Studio, *Dev Tunnels → Create a
   Tunnel* (acesso público), executar a API e copiar o endereço `https://….devtunnels.ms/` para:
   - Web: `ApiBaseUrl` em `src/MyHotels.Frontend/MyHotels.Frontend/appsettings.json`;
   - MAUI: `ApiBaseUrl` em `src/MyHotels.Maui/AppConfig.cs`.
5. **MAUI**: por omissão compila para Windows (e Mac Catalyst no macOS). Para Android/iOS (mesmo código,
   pastas `Platforms/`), compilar com `-p:IncluirMoveis=true` numa máquina com os workloads MAUI .NET 8
   android/ios instalados.

Fluxo de demonstração: consultar a oferta sem login → preparar a reserva → registar um Cliente →
ativá-lo na Gestão (Clientes) → entrar → reservar e pagar → na Gestão, confirmar a reserva e expedir
os documentos → ver o histórico em *As minhas reservas*.

## Base de dados para entrega

Com a API e a Gestão paradas:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\exportar-bd.ps1
```

Gera `entrega/BaseDados/` com `MyHotels.bak` e cópias de `MyHotels.mdf`/`MyHotels_log.ldf`.

## Alinhamento com as fichas

- Ficha 2: RCL partilhada + Blazor Web + Blazor Hybrid (MAUI).
- Fichas 3–6: Gestão com Identity, entidades, migrations, seed, NavMenu, CRUD com filtros,
  ordenação, paginação e imagens.
- Ficha 7: frontend dividido em 4 RCL (RCLAPI, RCLComum, RCLProdutos, RCLCompras).
- Fichas 7–8: API com Swagger e JWT, serviço de imagens (endereço da API + caminho), registo comum
  dos serviços nos dois hosts (`AddMyHotelsFrontend`), loja com frisos e carrinho segundo
  o esquema de interface obrigatório (barra, friso de hotéis, friso de categorias, carrossel com
  favoritos/INFO/carrinho e “A nossa sugestão”).
