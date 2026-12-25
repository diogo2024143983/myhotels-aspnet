# MyHotels — Modelo Entidade-Relacionamento (MER)

O modelo é implementado pelas classes de domínio em `src/MyHotels.Domain/Entities` e por
`ApplicationUser` (`src/MyHotels.Infrastructure/Identity`). As tabelas são criadas por *migrations*
do Entity Framework Core (`src/MyHotels.Infrastructure/Migrations`). As tabelas do ASP.NET Core
Identity (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, …) guardam utilizadores e perfis.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "tem"
    AspNetRoles ||--o{ AspNetUserRoles : "atribuído a"
    AspNetUsers ||--o{ Bookings : "faz (cliente)"
    Hotels ||--o{ Accommodations : "disponibiliza"
    AccommodationCategories ||--o{ Accommodations : "classifica"
    AvailabilityModes ||--o{ Accommodations : "define disponibilização"
    Bookings ||--|{ BookingItems : "contém"
    Accommodations ||--o{ BookingItems : "reservado em"

    AspNetUsers {
        string Id PK
        string Email UK
        string DisplayName
        string FirstName
        string LastName
        long Nif "9 dígitos, dígito de controlo"
        string PhoneNumberCustom "9xxxxxxxx"
        string PostalCode "1234-567"
        string Address
        bool IsActive
        int CustomerStatus "0 Pendente, 1 Ativo"
    }
    AspNetRoles {
        string Id PK
        string Name "Administrador, Funcionario, Cliente"
    }
    AspNetUserRoles {
        string UserId PK,FK
        string RoleId PK,FK
    }
    Hotels {
        int Id PK
        string Name UK
        string City
        string Description
        int Stars "1 a 5"
        string ImagePath
        bytes Image
        bool IsActive
    }
    AccommodationCategories {
        int Id PK
        string Name UK
        string Description
        string ImagePath
        bytes Image
        bool IsActive
    }
    AvailabilityModes {
        int Id PK
        string Name UK
        string Description
        bool IsActive
    }
    Accommodations {
        int Id PK
        int HotelId FK
        int CategoryId FK
        int AvailabilityModeId FK
        string Name
        string Description
        int Capacity "1 a 20"
        int Stock ">= 0"
        decimal BasePrice "> 0"
        decimal FinalPrice "> 0, base + margem"
        string ImagePath
        bytes Image
        bool IsListed "visível no frontend"
        bool IsAvailableForBooking "reserva online"
        bool IsActive
    }
    Bookings {
        int Id PK
        string CustomerId FK
        datetime CreatedAtUtc
        date CheckIn
        date CheckOut
        int Status "Pending, Confirmed, Rejected, Paid, Cancelled"
        decimal Total
        bool StockUpdated
        bool DocumentsExpedited
    }
    BookingItems {
        int Id PK
        int BookingId FK
        int AccommodationId FK
        int Quantity
        decimal UnitPrice "preço no momento da reserva"
    }
```

## Relações e integridade

| Relação | Cardinalidade | Ao apagar |
|---|---|---|
| Hotel → Alojamento | 1 : N | Restrict (não se apaga um hotel com alojamentos) |
| Categoria → Alojamento | 1 : N | Restrict |
| Modo de disponibilização → Alojamento | 1 : N | Restrict |
| Reserva → Item de reserva | 1 : N (pelo menos 1) | Cascade |
| Alojamento → Item de reserva | 1 : N | Restrict (não se apaga um alojamento com reservas) |
| Utilizador (Cliente) → Reserva | 1 : N | — |
| Utilizador ↔ Perfil | N : M (`AspNetUserRoles`) | Cascade |

Restrições na base de dados: nomes únicos de hotel, categoria e modo; `BasePrice > 0`,
`FinalPrice > 0`, `Stock >= 0`; preços `decimal(10,2)`.

`BookingItem.UnitPrice` guarda o preço no momento da reserva: alterações posteriores de preço
não mudam reservas já feitas. `Booking.Total` = Σ (preço unitário × quantidade) × noites.
