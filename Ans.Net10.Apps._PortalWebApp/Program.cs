using Ans.Net10.Web;



var builder1 = WebApplication.CreateBuilder(args);
builder1.Add_AnsNet10Web();



var app1 = builder1.Build();
await app1.Use_AnsNet10WebAsync();
await app1.RunAsync();
