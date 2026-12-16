using Ans.Net10.Web;



var builder1 = WebApplication.CreateBuilder(args);
builder1.Add_AnsNet10WebArm();
builder1.Services.AddOpenApi();



var app1 = builder1.Build();
await app1.Use_AnsNet10WebArmAsync();
await app1.RunAsync();
