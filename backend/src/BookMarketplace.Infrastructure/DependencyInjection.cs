using BookMarketplace.Application.Auth.Interfaces;
using BookMarketplace.Application.Books.Interfaces;
using BookMarketplace.Application.Categories;
using BookMarketplace.Application.Common;
using BookMarketplace.Domain.Entities;
using BookMarketplace.Infrastructure.Auth;
using BookMarketplace.Infrastructure.Catalog;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BookMarketplace.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogInfrastructure(
        this IServiceCollection services)
    {
        services.AddOptions<StorageOptions>()
            .BindConfiguration(StorageOptions.SectionName);

        services.AddSingleton<IImageStorage, LocalImageStorage>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ISellerService, SellerService>();

        return services;
    }

    public static IServiceCollection AddAuthInfrastructure(
        this IServiceCollection services)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}