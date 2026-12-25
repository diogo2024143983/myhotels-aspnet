using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyHotels.Domain.Entities;
using MyHotels.Domain.Identity;
using MyHotels.Infrastructure.Identity;

namespace MyHotels.Infrastructure.Data;

/// <summary>
/// Cria a base de dados (migrations), os perfis, os utilizadores de demonstração e os dados
/// de catálogo e reservas necessários para demonstrar todas as funcionalidades.
/// Cada registo é garantido pelo nome/email, por isso pode correr em cada arranque
/// e completa uma base de dados já existente sem duplicar dados.
/// </summary>
public static class Inicializacao
{
    public static async Task InicializarAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        await CriarUtilizadoresAsync(userManager);
        await CriarCatalogoAsync(db);
        await CriarReservasAsync(db, userManager);
    }

    // ------------------------------------------------------------------ utilizadores

    private static async Task CriarUtilizadoresAsync(UserManager<ApplicationUser> userManager)
    {
        await EnsureUserAsync(userManager, new SeedUser(AppConfig.AdminEmail, AppConfig.AdminPassword,
            "Administrador MyHotels", AppRoles.Administrador, CustomerStatus.Active, true));
        await EnsureUserAsync(userManager, new SeedUser(AppConfig.StaffEmail, AppConfig.StaffPassword,
            "Funcionário MyHotels", AppRoles.Funcionario, CustomerStatus.Active, true));
        await EnsureUserAsync(userManager, new SeedUser(AppConfig.Staff2Email, AppConfig.StaffPassword,
            "Funcionário Inativo", AppRoles.Funcionario, CustomerStatus.Active, false));

        await EnsureUserAsync(userManager, new SeedUser(AppConfig.ClienteEmail, AppConfig.ClientePassword,
            "Ana Cliente", AppRoles.Cliente, CustomerStatus.Active, true,
            "Ana", "Cliente", 123456789L, "912345678", "3000-123", "Rua da Sofia, 10, Coimbra"));
        await EnsureUserAsync(userManager, new SeedUser(AppConfig.Cliente2Email, AppConfig.ClientePassword,
            "João Viajante", AppRoles.Cliente, CustomerStatus.Active, true,
            "João", "Viajante", 234567899L, "923456789", "1100-200", "Rua Augusta, 50, Lisboa"));
        await EnsureUserAsync(userManager, new SeedUser(AppConfig.ClientePendenteEmail, AppConfig.ClientePassword,
            "Maria Pendente", AppRoles.Cliente, CustomerStatus.Pending, true,
            "Maria", "Pendente", 245678905L, "934567890", "4000-300", "Rua de Santa Catarina, 5, Porto"));
        await EnsureUserAsync(userManager, new SeedUser(AppConfig.ClienteInativoEmail, AppConfig.ClientePassword,
            "Rui Inativo", AppRoles.Cliente, CustomerStatus.Active, false,
            "Rui", "Inativo", 256789010L, "961234567", "8000-400", "Avenida da República, 2, Faro"));
    }

    private sealed record SeedUser(
        string Email,
        string Password,
        string DisplayName,
        string Role,
        CustomerStatus CustomerStatus,
        bool IsActive,
        string? FirstName = null,
        string? LastName = null,
        long? Nif = null,
        string? Phone = null,
        string? PostalCode = null,
        string? Address = null);

    private static async Task EnsureUserAsync(UserManager<ApplicationUser> userManager, SeedUser seed)
    {
        var user = await userManager.FindByEmailAsync(seed.Email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = seed.Email,
                Email = seed.Email,
                EmailConfirmed = true,
                DisplayName = seed.DisplayName,
                FirstName = seed.FirstName,
                LastName = seed.LastName,
                Nif = seed.Nif,
                PhoneNumberCustom = seed.Phone,
                PostalCode = seed.PostalCode,
                Address = seed.Address,
                IsActive = seed.IsActive,
                CustomerStatus = seed.CustomerStatus
            };

            var result = await userManager.CreateAsync(user, seed.Password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Não foi possível criar o utilizador {seed.Email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, seed.Role))
        {
            await userManager.AddToRoleAsync(user, seed.Role);
        }
    }

    // ------------------------------------------------------------------ catálogo

    private static async Task CriarCatalogoAsync(ApplicationDbContext db)
    {
        var standard = await EnsureCategoryAsync(db, "Quarto Standard", "Quartos clássicos para 1 a 4 pessoas.", "cat-standard.jpg");
        var suite = await EnsureCategoryAsync(db, "Suite", "Suites com sala de estar.", "cat-suite.jpg");
        var apartamento = await EnsureCategoryAsync(db, "Apartamento", "Apartamentos com cozinha equipada.", "cat-apartamento.jpg");

        var online = await EnsureModeAsync(db, "Reserva online", "Disponível para reserva no frontend.");
        var listagem = await EnsureModeAsync(db, "Apenas listagem", "Visível no frontend, sem reserva imediata.");
        var balcao = await EnsureModeAsync(db, "Balcão", "Reserva apenas presencial, no hotel.");

        var coimbra = await EnsureHotelAsync(db, "MyHotels Coimbra", "Coimbra", "Hotel urbano junto à baixa e à universidade.", 4, "hotel-coimbra.jpg");
        var lisboa = await EnsureHotelAsync(db, "MyHotels Lisboa Centro", "Lisboa", "Aparthotel no centro da capital.", 5, "hotel-lisboa.jpg");
        var porto = await EnsureHotelAsync(db, "MyHotels Porto Ribeira", "Porto", "Vista sobre o Douro e a Ribeira.", 4, "hotel-porto.jpg");
        var faro = await EnsureHotelAsync(db, "MyHotels Aparthotel Faro", "Faro", "Aparthotel a dois passos da marina.", 3, "hotel-faro.jpg");

        var alojamentos = new[]
        {
            // nome, hotel, categoria, modo, capacidade, stock, preço base, listado, reservável, ativo, imagem, descrição
            new SeedAccommodation("Quarto Duplo Rio", coimbra, standard, online, 2, 8, 70m, true, true, true, "duplo-rio.jpg", "Vista parcial para o Mondego, cama de casal."),
            new SeedAccommodation("Suite Executiva", coimbra, suite, online, 3, 3, 120m, true, true, true, "suite-executiva.jpg", "Suite com sala de estar e secretária."),
            new SeedAccommodation("Quarto Single Universidade", coimbra, standard, online, 1, 6, 50m, true, true, true, "single-universidade.jpg", "Quarto individual com vista para a Alta."),
            new SeedAccommodation("Quarto Familiar Mondego", coimbra, standard, balcao, 4, 2, 95m, true, false, true, "familiar-mondego.jpg", "Duas camas de casal. Reserva apenas no balcão."),
            new SeedAccommodation("Apartamento T1 Chiado", lisboa, apartamento, online, 4, 5, 95m, true, true, true, "t1-chiado.jpg", "Apartamento com cozinha equipada no Chiado."),
            new SeedAccommodation("Apartamento T2 Avenida", lisboa, apartamento, online, 6, 3, 150m, true, true, true, "t2-avenida.jpg", "Dois quartos, sala ampla e varanda para a Avenida."),
            new SeedAccommodation("Suite Tejo", lisboa, suite, online, 2, 2, 180m, true, true, true, "suite-tejo.jpg", "Suite panorâmica com vista para o Tejo."),
            new SeedAccommodation("Estúdio Bairro Alto", lisboa, apartamento, online, 2, 4, 80m, true, true, false, "estudio-bairro-alto.jpg", "Estúdio em remodelação (inativo)."),
            new SeedAccommodation("Quarto Twin Ribeira", porto, standard, listagem, 2, 10, 80m, true, false, true, "twin-ribeira.jpg", "Listagem promocional sem reserva online."),
            new SeedAccommodation("Suite Douro", porto, suite, online, 3, 2, 160m, true, true, true, "suite-douro.jpg", "Suite com sala e vista sobre o rio Douro."),
            new SeedAccommodation("Apartamento T1 Foz", porto, apartamento, online, 3, 4, 110m, true, true, true, "t1-foz.jpg", "Apartamento junto à praia da Foz."),
            new SeedAccommodation("Quarto Duplo Clérigos", porto, standard, online, 2, 6, 75m, false, true, true, "duplo-clerigos.jpg", "Ainda não publicado no frontend (não listado)."),
            new SeedAccommodation("Apartamento T1 Marina", faro, apartamento, online, 3, 6, 85m, true, true, true, "t1-marina.jpg", "Apartamento com varanda para a marina."),
            new SeedAccommodation("Apartamento T2 Praia", faro, apartamento, listagem, 5, 3, 130m, true, false, true, "t2-praia.jpg", "Disponível brevemente. Apenas listagem.")
        };

        foreach (var seed in alojamentos)
        {
            await EnsureAccommodationAsync(db, seed);
        }
    }

    private sealed record SeedAccommodation(
        string Name,
        Hotel Hotel,
        AccommodationCategory Category,
        AvailabilityMode Mode,
        int Capacity,
        int Stock,
        decimal BasePrice,
        bool IsListed,
        bool IsAvailableForBooking,
        bool IsActive,
        string ImageFile,
        string Description);

    private static async Task<AccommodationCategory> EnsureCategoryAsync(ApplicationDbContext db, string name, string description, string imageFile)
    {
        var category = await db.AccommodationCategories.FirstOrDefaultAsync(x => x.Name == name);
        if (category is null)
        {
            category = new AccommodationCategory { Name = name, Description = description, IsActive = true };
            db.AccommodationCategories.Add(category);
        }

        if (category.Image is null)
        {
            category.ImagePath = imageFile;
            category.Image = LerImagem(imageFile);
        }

        await db.SaveChangesAsync();
        return category;
    }

    private static async Task<AvailabilityMode> EnsureModeAsync(ApplicationDbContext db, string name, string description)
    {
        var mode = await db.AvailabilityModes.FirstOrDefaultAsync(x => x.Name == name);
        if (mode is null)
        {
            mode = new AvailabilityMode { Name = name, Description = description, IsActive = true };
            db.AvailabilityModes.Add(mode);
            await db.SaveChangesAsync();
        }

        return mode;
    }

    private static async Task<Hotel> EnsureHotelAsync(ApplicationDbContext db, string name, string city, string description, int stars, string imageFile)
    {
        var hotel = await db.Hotels.FirstOrDefaultAsync(x => x.Name == name);
        if (hotel is null)
        {
            hotel = new Hotel { Name = name, City = city, Description = description, Stars = stars, IsActive = true };
            db.Hotels.Add(hotel);
        }

        if (hotel.Image is null)
        {
            hotel.ImagePath = imageFile;
            hotel.Image = LerImagem(imageFile);
        }

        await db.SaveChangesAsync();
        return hotel;
    }

    private static async Task EnsureAccommodationAsync(ApplicationDbContext db, SeedAccommodation seed)
    {
        var item = await db.Accommodations.FirstOrDefaultAsync(x => x.Name == seed.Name && x.HotelId == seed.Hotel.Id);
        if (item is null)
        {
            item = new Accommodation
            {
                Name = seed.Name,
                HotelId = seed.Hotel.Id,
                CategoryId = seed.Category.Id,
                AvailabilityModeId = seed.Mode.Id,
                Description = seed.Description,
                Capacity = seed.Capacity,
                Stock = seed.Stock,
                BasePrice = seed.BasePrice,
                FinalPrice = AppConfig.PrecoFinal(seed.BasePrice),
                IsListed = seed.IsListed,
                IsAvailableForBooking = seed.IsAvailableForBooking,
                IsActive = seed.IsActive
            };
            db.Accommodations.Add(item);
        }

        if (item.Image is null)
        {
            item.ImagePath = seed.ImageFile;
            item.Image = LerImagem(seed.ImageFile);
        }

        await db.SaveChangesAsync();
    }

    /// <summary>Lê uma imagem de demonstração embebida no assembly (Data/SeedImages).</summary>
    private static byte[]? LerImagem(string ficheiro)
    {
        using var stream = typeof(Inicializacao).Assembly.GetManifestResourceStream($"SeedImages.{ficheiro}");
        if (stream is null)
        {
            return null;
        }

        using var memoria = new MemoryStream();
        stream.CopyTo(memoria);
        return memoria.ToArray();
    }

    // ------------------------------------------------------------------ reservas

    /// <summary>
    /// Cria reservas de demonstração em todos os estados (só se ainda não houver reservas).
    /// As reservas pagas/confirmadas já descontaram stock, tal como no fluxo real.
    /// </summary>
    private static async Task CriarReservasAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        if (await db.Bookings.AnyAsync())
        {
            return;
        }

        var ana = await userManager.FindByEmailAsync(AppConfig.ClienteEmail);
        var joao = await userManager.FindByEmailAsync(AppConfig.Cliente2Email);
        var rui = await userManager.FindByEmailAsync(AppConfig.ClienteInativoEmail);
        if (ana is null || joao is null || rui is null)
        {
            return;
        }

        var porNome = await db.Accommodations.ToDictionaryAsync(x => x.Name);
        var hoje = DateOnly.FromDateTime(DateTime.Today);

        Booking Nova(string clienteId, int diasAteCheckIn, int noites, BookingStatus estado, bool docs, int diasDesdeCriacao,
            params (string Alojamento, int Quantidade)[] itens)
        {
            var booking = new Booking
            {
                CustomerId = clienteId,
                CheckIn = hoje.AddDays(diasAteCheckIn),
                CheckOut = hoje.AddDays(diasAteCheckIn + noites),
                Status = estado,
                DocumentsExpedited = docs,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-diasDesdeCriacao)
            };

            foreach (var (nome, quantidade) in itens)
            {
                var alojamento = porNome[nome];
                booking.Items.Add(new BookingItem
                {
                    AccommodationId = alojamento.Id,
                    Quantity = quantidade,
                    UnitPrice = alojamento.FinalPrice
                });
            }

            booking.Total = booking.CalcularTotal();

            // Pagas e confirmadas ainda por usufruir ocupam stock (mesma regra da API e da Gestão).
            if ((estado is BookingStatus.Paid or BookingStatus.Confirmed) && booking.CheckOut >= hoje)
            {
                foreach (var item in booking.Items)
                {
                    porNome.Values.First(x => x.Id == item.AccommodationId).Stock -= item.Quantity;
                }

                booking.StockUpdated = true;
            }

            return booking;
        }

        db.Bookings.AddRange(
            Nova(ana.Id, 10, 2, BookingStatus.Pending, false, 1, ("Quarto Duplo Rio", 1)),
            Nova(ana.Id, 20, 3, BookingStatus.Paid, false, 3, ("Apartamento T1 Chiado", 1), ("Suite Tejo", 1)),
            Nova(ana.Id, 5, 2, BookingStatus.Confirmed, true, 12, ("Suite Douro", 1)),
            Nova(ana.Id, -30, 4, BookingStatus.Confirmed, true, 45, ("Apartamento T1 Marina", 2)),
            Nova(joao.Id, 15, 1, BookingStatus.Paid, false, 2, ("Suite Executiva", 1), ("Quarto Single Universidade", 2)),
            Nova(joao.Id, 8, 2, BookingStatus.Rejected, false, 6, ("Apartamento T2 Avenida", 1)),
            Nova(joao.Id, 25, 5, BookingStatus.Cancelled, false, 4, ("Apartamento T1 Foz", 1)),
            Nova(joao.Id, 40, 3, BookingStatus.Pending, false, 0, ("Apartamento T1 Marina", 1)),
            Nova(rui.Id, -60, 2, BookingStatus.Confirmed, true, 70, ("Quarto Duplo Rio", 2)));

        await db.SaveChangesAsync();
    }
}
