using Ans.Net10.Web;
using Ans.Net10.Web.Api;



var builder1 = WebApplication.CreateBuilder(args);
builder1.Add_AnsNet10Web();



var app1 = builder1.Build();
app1.AnsApi_Console("/_system/console");
app1.AnsApi_Compile("/_system/compilation");

await app1.Use_AnsNet10WebAsync();
await app1.RunAsync();
