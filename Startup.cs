using AspNetCoreRateLimit;
using first.Configurations;
using first.Data;
using first.Data.Helper;
using first.Data.Models;
using first.IRepository;
using first.Models;
using first.Repository;
using first.security.Default;
using first.security.DynamicRole;
using first.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace first
{
    public class Startup
    {
        public string ConnectionString { get; set; }
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
            ConnectionString = configuration.GetConnectionString("SqlConnection");
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {


            services.AddDbContext<DataBaseContext>(options =>
                options.UseSqlServer(ConnectionString)
            );

            var tokenValidationParameters = new TokenValidationParameters()
            {

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(Configuration["JWT:Secret"])),
                ValidateIssuer = true,
                ValidIssuer = Configuration["JWT:Issuer"],

                ValidateAudience = true,
                ValidAudience = Configuration["JWT:Audience"],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
            services.AddSingleton(tokenValidationParameters);


            // add identity
            services.AddIdentity<ApiUser, IdentityRole>()
                .AddEntityFrameworkStores<DataBaseContext>()
                .AddDefaultTokenProviders();
             services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
             
            
                // Add Jwt Bearer
                .AddJwtBearer(options =>
                {
                    options.SaveToken = true;
                    options.RequireHttpsMetadata = false;
                    options.TokenValidationParameters = tokenValidationParameters;
                });





            services.ConfigureHttpCacheHeaders();
            services.AddResponseCaching();
            services.AddAuthorization(options =>
            {
                options.AddPolicy("DynamicRole", policy =>
                policy.Requirements.Add(new DynamicRoleRequirement()));
                });
            //in 2 KHAT  va cors mosshkel ijad mikonan
            //services.ConfigureJWT(Configuration);
            services.ConfigureIdentity();



           // services.AddControllers();

            services.AddAutoMapper(typeof(MapperInitiallizer));
            services.AddTransient<IUnitOfWork, UnitofWork>();
            services.AddScoped<IAuthManager, AuthManager>();
            // barayer dynamic role
             //services.AddScoped<RoleManager<IdentityRole>>();
          
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "first", Version = "v1" });
           

            // baraye validate JWT
            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme()
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "JWT Authorization header using the Bearer scheme. \r\n\r\n Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\nExample: \"Bearer 12345abcdef\"",
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                          new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "Bearer"
                                }
                            },
                            new string[] {}
                    }
                });

            });


            services.AddControllers(config => {
                config.CacheProfiles.Add("120SecondsDuration", new CacheProfile
                {
                    Duration = 120
                });
            }).AddNewtonsoftJson(op =>
            op.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore);

            services.AddMvc();
            //services.ConfigureVersoning();
            services.AddMemoryCache();
            services.AddHttpContextAccessor();
            services.AddTransient<IUtilities, Utilities>();
            //services.AddScoped<IMessageSender, MessageSender>();
            //in transient baiad bashe
            services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();
            
           services.AddSingleton<IAuthorizationHandler, DynamicRoleHandler>();

            //services.AddSingleton<IAuthorizationHandler, ClaimHandler>();

        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IServiceProvider serviceProvider, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {

                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "first v1"));
            }
            
            app.UseHttpsRedirection();

            app.UseRouting();

            //Authentication & Authorization
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseSwagger();
            //app.UseSwaggerUI(c =>

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });

            app.ConfigureExceptionHandler();
            app.UseCors("AllowAll");
            app.UseResponseCaching();
            app.UseHttpCacheHeaders();

        }
        //private bool ClaimOrRole(AuthorizationHandlerContext context)
        //   => context.User.HasClaim(ClaimTypesStore.EmployeeList, true.ToString()) ||
        //      context.User.IsInRole("Admin");
    }
}
