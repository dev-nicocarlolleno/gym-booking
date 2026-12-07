using System.Reflection;
using GymBooking.Api.Controllers;
using GymBooking.Domain.Abstractions;

namespace GymBooking.ArchitectureTests;

/// <summary>One anchor type per layer, so the tests can load each assembly.</summary>
internal static class Layers
{
    public static readonly Assembly Domain = typeof(Result).Assembly;
    public static readonly Assembly Application = typeof(Application.DependencyInjection).Assembly;
    public static readonly Assembly Infrastructure = typeof(Infrastructure.DependencyInjection).Assembly;
    public static readonly Assembly Api = typeof(ApiController).Assembly;

    public const string DomainNamespace = "GymBooking.Domain";
    public const string ApplicationNamespace = "GymBooking.Application";
    public const string InfrastructureNamespace = "GymBooking.Infrastructure";
    public const string ApiNamespace = "GymBooking.Api";

    public const string EntityFrameworkCore = "Microsoft.EntityFrameworkCore";
    public const string AspNetCore = "Microsoft.AspNetCore";
}