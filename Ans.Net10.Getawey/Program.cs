using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Primitives;
using System.Collections.Frozen;



var builder1 = WebApplication.CreateBuilder(args);

var redirectsConfig1 = new ConfigurationBuilder()
    .SetBasePath(builder1.Environment.ContentRootPath)
    .AddJsonFile("redirects.json", optional: true, reloadOnChange: true)
    .Build();

builder1.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Clear();
});

builder1.Services.AddReverseProxy()
    .LoadFromConfig(builder1.Configuration.GetSection("ReverseProxy"));



var app1 = builder1.Build();

app1.UseForwardedHeaders();

var rulesCache1 = _buildRedirectRules(redirectsConfig1);
ChangeToken.OnChange(
    () => redirectsConfig1.GetReloadToken(),
    () => Volatile.Write(ref rulesCache1, _buildRedirectRules(redirectsConfig1)));

app1.Use(async (context, next) =>
{
    var path1 = context.Request.Path.Value;
    if (!string.IsNullOrEmpty(path1) && path1.Length > 1)
    {
        var currentRules1 = Volatile.Read(ref rulesCache1);
        foreach (var rule1 in currentRules1)
        {
            if (path1.Equals(rule1.Prefix, StringComparison.OrdinalIgnoreCase))
            {
                context.Response.Redirect(
                    $"{rule1.Target}{context.Request.QueryString}",
                    permanent: rule1.IsPermanent);
                return;
            }

            if (path1.StartsWith(rule1.PrefixWithSlash, StringComparison.OrdinalIgnoreCase))
            {
                var suffix1 = path1[rule1.Prefix.Length..];
                context.Response.Redirect(
                    $"{rule1.Target}{suffix1}{context.Request.QueryString}",
                    permanent: rule1.IsPermanent);
                return;
            }
        }
    }

    await next();
});

app1.MapReverseProxy();

app1.Run();





static FrozenSet<RedirectRule> _buildRedirectRules(IConfiguration config)
{
    var list1 = new List<RedirectRule>();
    _appendSection(list1, config.GetSection("Permanent"), isPermanent: true);
    _appendSection(list1, config.GetSection("Temporary"), isPermanent: false);
    // Более длинные префиксы (например, /poliklass/energy_2026) проверяются первыми
    return list1
        .OrderByDescending(x => x.Prefix.Length)
        .ToFrozenSet();
}



static void _appendSection(
    List<RedirectRule> list,
    IConfigurationSection section,
    bool isPermanent)
{
    foreach (var item1 in section.GetChildren())
    {
        if (string.IsNullOrWhiteSpace(item1.Value))
            continue;

        var prefix1 = $"/{item1.Key.Trim('/')}";
        var target1 = item1.Value.TrimEnd('/');
        list.Add(new RedirectRule(prefix1, $"{prefix1}/", target1, isPermanent));
    }
}



internal sealed record RedirectRule(
    string Prefix,
    string PrefixWithSlash,
    string Target,
    bool IsPermanent);
