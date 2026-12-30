using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Design.Internal;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Design;
using Microsoft.EntityFrameworkCore.Scaffolding;
using Microsoft.EntityFrameworkCore.Sqlite.Design.Internal;
using Microsoft.EntityFrameworkCore.SqlServer.Design.Internal;
using Microsoft.Extensions.DependencyInjection;
using Npgsql.EntityFrameworkCore.PostgreSQL.Design.Internal;
using Rocket.Surgery.LaunchPad.Primitives.Generated;

namespace Primitives.Behavior.Tests;

/// <summary>
///     The two ways to put domain primitives in a model, the EF Core joint and <c>ConfigureDomainPrimitives()</c>, make the same one, and an
///     application that uses both has it once. No test here opens a connection to a server: a model and its migration need none.
/// </summary>
public class EntityFrameworkModelTests
{
    public enum Database
    {
        PostgreSql,
        SqlServer,
        Sqlite,
    }

    public enum Way
    {
        Joint,
        ConfigureDomainPrimitives,
        Both,
    }

    // Everything EF Core knows of the model, then the migration, the snapshot and the script it makes: one text, so a difference of any kind
    // shows. The migration is verified, so the two can't become the same by both being wrong.
    [Test]
    [Arguments(Database.PostgreSql)]
    [Arguments(Database.SqlServer)]
    [Arguments(Database.Sqlite)]
    public async Task Should_Be_The_Same_Both_Ways(Database database)
    {
        var joint = await Describe(Way.Joint);
        await ( await Describe(Way.ConfigureDomainPrimitives) ).Should().BeEqualTo(joint);
        await ( await Describe(Way.Both) ).Should().BeEqualTo(joint);

        await using var application = new Application(Way.Joint, database, Everything);
        await Verify(Migration(application.Context, database).Code, "cs");

        async Task<string> Describe(Way way)
        {
            await using var application = new Application(way, database, Everything);
            var (code, snapshot) = Migration(application.Context, database);
            return ModelText.Describe(application.Model) + code + snapshot + application.Context.Database.GenerateCreateScript();
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Let_The_Application_Decide(
        [Matrix(Way.Joint, Way.ConfigureDomainPrimitives, Way.Both)]
        Way way
    )
    {
        await using var application = new Application(way, Database.SqlServer, Everything);

        await Columns<OwnSettings>(application).Should().BeEqualTo(
            """
            Id: int
            AttributeLength: nvarchar(77), max length 77
            AttributePrecision: decimal(9,4), precision 9, scale 4
            AttributeType: varchar(500)
            AttributeUnicode: varchar(320), max length 320
            Converted: nvarchar(max)
            Length: nvarchar(500), max length 500
            Precision: decimal(9,2), precision 9, scale 2
            Type: numeric(9,4)
            TypeWithoutSize: varchar(320), max length 320
            """
        );
        // A foreign key has the column of the key it refers to, whatever the application made of that.
        await Columns<ShortKey>(application).Should().BeEqualTo("Id: varchar(20), max length 20");
        await Columns<ConvertedKey>(application).Should().BeEqualTo("Id: nvarchar(450)");
        await Columns<References>(application).Should().BeEqualTo(
            """
            Id: int
            ConvertedId: nvarchar(450)
            NumericId: decimal(5,1), precision 5, scale 1
            ShortId: varchar(20), max length 20
            """
        );
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Map_Only_What_Entity_Framework_Would(
        [Matrix(Way.Joint, Way.ConfigureDomainPrimitives, Way.Both)]
        Way way
    )
    {
        await using var application = new Application(way, Database.PostgreSql, Everything);
        var entity = application.Model.FindEntityType(typeof(Unmapped))!;

        await entity.GetProperties().Select(z => z.Name).Should().BeEquivalentTo([nameof(Unmapped.Id)]);
        await entity.GetComplexProperties().Select(z => z.Name).Should().BeEquivalentTo([nameof(Unmapped.PrivateSetter)]);
    }

    // The key of an entity that shares it with another is the other's, as it is with a Guid.
    [Test]
    [MatrixDataSource]
    public async Task Should_Generate_The_Keys_That_Are_The_Entitys_Own(
        [Matrix(Way.Joint, Way.ConfigureDomainPrimitives, Way.Both)]
        Way way
    )
    {
        await using var application = new Application(way, Database.PostgreSql, Everything);

        await Generated<Values>().Should().BeTrue();
        await Generated<Detail>().Should().BeFalse();
        await Generated<NeverGenerated>().Should().BeFalse();

        bool Generated<T>()
        {
            var key = application.Model.FindEntityType(typeof(T))!.FindPrimaryKey()!.Properties.Single();
            return key.ValueGenerated == ValueGenerated.OnAdd && key.GetValueGeneratorFactory() is not null;
        }
    }

    // The snapshot is one from before the length and precision were part of the model: the columns have them already, so nothing is altered.
    [Test]
    [MatrixDataSource]
    public async Task Should_Need_No_Migration_For_The_Length_And_Precision_Of_An_Existing_Column(
        [Matrix(Way.Joint, Way.ConfigureDomainPrimitives, Way.Both)]
        Way way
    )
    {
        await using var application = new Application(way, Database.PostgreSql, static model => model.Entity<Existing>().ToTable("Existing"));
        var context = application.Context;
        var before = context.GetService<IModelRuntimeInitializer>().Initialize(( (IMutableModel)new ExistingSnapshot().Model ).FinalizeModel(), designTime: true, validationLogger: null);

        var operations = context.GetService<IMigrationsModelDiffer>().GetDifferences(before.GetRelationalModel(), application.Model.GetRelationalModel());

        await operations.Select(z => z.GetType().Name).Should().BeEmpty();
        await application.Model.FindEntityType(typeof(Existing))!.FindProperty(nameof(Existing.Email))!.GetMaxLength().Should().BeEqualTo(320);
    }

    // What `dotnet ef dbcontext optimize` does. It can't write a value generator that is only a delegate, nor (whatever the way) a domain
    // primitive that is a struct, whose default value has no value to write.
    [Test]
    [MatrixDataSource]
    public async Task Should_Be_Part_Of_A_Compiled_Model(
        [Matrix(Way.Joint, Way.ConfigureDomainPrimitives, Way.Both)]
        Way way
    )
    {
        await using var application = new Application(way, Database.PostgreSql, static model => model.Entity<Classes>());
        await using var services = DesignTimeServices(application.Context, Database.PostgreSql);
        await using var scope = services.CreateAsyncScope();
        var options = new CompiledModelCodeGenerationOptions { ContextType = typeof(ModelContext), Language = "C#", ModelNamespace = "Sample" };

        var files = scope.ServiceProvider.GetRequiredService<ICompiledModelCodeGeneratorSelector>().Select(options).GenerateModel(application.Model, options);

        await files.Any(z => z.Code.Contains("LaunchPadPrimitivesStrongIdValueGeneratorFactory", StringComparison.Ordinal)).Should().BeTrue();
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Store_And_Read_Lists_Optional_Value_Objects_And_New_Keys(
        [Matrix(Way.Joint, Way.ConfigureDomainPrimitives, Way.Both)]
        Way way
    )
    {
        await using var application = new Application(way, Database.Sqlite, static model => model.Entity<Stored>());
        var context = application.Context;
        var email = EmailAddress.Create("ada@example.com");
        var stay = Stay.Create(new(2026, 1, 1), new(2026, 1, 3));
        await context.Database.EnsureCreatedAsync();
        context.Add(new Stored { Emails = [email], Statuses = [OrderStatus.Processing], Stay = stay });
        context.Add(new Stored());
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var full = await context.Set<Stored>().SingleAsync(z => z.Emails.Contains(email));
        var empty = await context.Set<Stored>().SingleAsync(z => z.Stay == null);

        await full.Id.Value.Version.Should().BeEqualTo(7);
        await full.Statuses.Single().Should().BeEqualTo(OrderStatus.Processing);
        await full.Stay.Should().BeEqualTo(stay);
        await empty.Emails.Should().BeEmpty();
        await empty.Id.Should().NotBeEqualTo(full.Id);
    }

    private static void Everything(ModelBuilder model)
    {
        model.Entity<Values>().ComplexProperty(z => z.Complex);
        model.Entity<Values>().OwnsOne(z => z.Owned);
        model.Entity<Values>().HasAlternateKey(z => z.Sku);
        model.Entity<Lists>().PrimitiveCollection(z => z.Short).ElementType(z => z.HasMaxLength(50));
        model.Entity<Lists>().Property(z => z.Converted).HasConversion(z => string.Join(',', z.Select(x => x.Value)), z => z.Split(',').Select(EmailAddress.Create).ToList());
        model.Entity<Lists>().ComplexCollection(z => z.Prices, z => z.ToJson());
        model.Entity<OwnSettings>(
            entity =>
            {
                entity.Property(z => z.Length).HasMaxLength(500);
                entity.Property(z => z.Precision).HasPrecision(9);
                entity.Property(z => z.Type).HasColumnType("numeric(9,4)");
                entity.Property(z => z.TypeWithoutSize).HasColumnType("varchar");
                entity.Property(z => z.Converted).HasConversion(z => z.Value + "!", z => EmailAddress.Create(z.TrimEnd('!')));
            }
        );
        model.Entity<ShortKey>().Property(z => z.Id).HasMaxLength(20).IsUnicode(false);
        model.Entity<ConvertedKey>().Property(z => z.Id).HasConversion(z => z.Value.ToString("N"), z => CustomerId.Create(Guid.Parse(z)));
        model.Entity<NumericKey>().Property(z => z.Id).HasPrecision(5, 1);
        model.Entity<References>();
        model.Entity<Unmapped>().Ignore(z => z.Ignored);
        model.Entity<Master>().HasOne(z => z.Detail).WithOne().HasForeignKey<Detail>(z => z.Id);
        model.Entity<CompositeKey>().HasKey(z => new { z.Customer, z.Email });
        model.Entity<NumberKey>().Property(z => z.Id).ValueGeneratedOnAdd();
        model.Entity<NeverGenerated>().Property(z => z.Id).ValueGeneratedNever();
        model.Entity<Animal>();
        model.Entity<Dog>();
    }

    private static string Columns<T>(Application application) =>
        string.Join(
            '\n',
            application.Model.FindEntityType(typeof(T))!.GetProperties().Select(
                z => $"{z.Name}: {z.GetColumnType()}"
                  + ( z.GetMaxLength() is { } length ? $", max length {length}" : "" )
                  + ( z.GetPrecision() is { } precision ? $", precision {precision}" : "" )
                  + ( z.GetScale() is { } scale ? $", scale {scale}" : "" )
            )
        );

    // What `dotnet ef migrations add` does.
    private static (string Code, string Snapshot) Migration(DbContext context, Database database)
    {
        using var services = DesignTimeServices(context, database);
        using var scope = services.CreateScope();
        var migration = scope.ServiceProvider.GetRequiredService<IMigrationsScaffolder>().ScaffoldMigration("Initial", "Sample");

        // The migration is named after the time.
        return (WithoutTime(migration.MigrationCode), WithoutTime(migration.SnapshotCode));

        string WithoutTime(string code) => code.Replace(migration.MigrationId, "Initial", StringComparison.Ordinal);
    }

#pragma warning disable EF1001 // Internal EF Core API usage: the only way to it but the tool itself.
    private static ServiceProvider DesignTimeServices(DbContext context, Database database)
    {
        var services = new ServiceCollection();
        services.AddEntityFrameworkDesignTimeServices(new OperationReporter(null)).AddDbContextDesignTimeServices(context);
        IDesignTimeServices provider = database switch
        {
            Database.PostgreSql => new NpgsqlDesignTimeServices(),
            Database.SqlServer => new SqlServerDesignTimeServices(),
            Database.Sqlite => new SqliteDesignTimeServices(),
            _ => throw new ArgumentOutOfRangeException(nameof(database)),
        };
        provider.ConfigureDesignTimeServices(services);
        return services.BuildServiceProvider();
    }
#pragma warning restore EF1001

    /// <summary>
    ///     An application with one context, which gets its domain primitives one way or both.
    /// </summary>
    private sealed class Application : IAsyncDisposable
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");
        private readonly ServiceProvider _services;

        public Application(Way way, Database database, Action<ModelBuilder> build)
        {
            _connection.Open();
            var services = new ServiceCollection();
            services.AddSingleton(new ModelSettings(way != Way.Joint, build));
            services.AddDbContext<ModelContext>(
                options =>
                {
                    // The model is cached by the type of the context, and here one type has many.
                    options.EnableServiceProviderCaching(false);
                    _ = database switch
                    {
                        Database.PostgreSql => options.UseNpgsql("Host=nowhere.invalid"),
                        Database.SqlServer => options.UseSqlServer("Server=nowhere.invalid"),
                        Database.Sqlite => options.UseSqlite(_connection),
                        _ => throw new ArgumentOutOfRangeException(nameof(database)),
                    };
                }
            );
            // what LaunchPadPrimitivesEntityFrameworkJoint does
            if (way != Way.ConfigureDomainPrimitives) LaunchPadPrimitives.ConfigureDbContexts(services);
            _services = services.BuildServiceProvider();
            Context = _services.GetRequiredService<ModelContext>();
        }

        public ModelContext Context { get; }

        public IModel Model => Context.GetService<IDesignTimeModel>().Model;

        public async ValueTask DisposeAsync()
        {
            await _services.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    // Every member of these is there for its type or its name: a kind of domain primitive, as a struct and as a class, nullable and not.
    public sealed class Values
    {
        public CustomerId Id { get; set; }
        public EmailAddress Email { get; set; }
        public EmailAddress? OptionalEmail { get; set; }
        public LastName Name { get; set; } = null!;
        public LastName? OptionalName { get; set; }
        public Unconstrained Unconstrained { get; set; }
        public Pin Pin { get; set; }
        public Country Country { get; set; }
        public Score Score { get; set; }
        public Score? OptionalScore { get; set; }
        public MovieRating Rating { get; set; }
        public MovieRating? OptionalRating { get; set; }
        public UnitPrice Price { get; set; } = null!;
        public Distance Distance { get; set; }
        public Ratio Ratio { get; set; }
        public Level Level { get; set; }
        public CenturyDay Day { get; set; }
        public CenturyDay? OptionalDay { get; set; }
        public ShiftStartTime Shift { get; set; }
        public GlobalTimestamp Timestamp { get; set; }
        public Moment? OptionalMoment { get; set; }
        public AccountId Account { get; set; } = null!;
        public AccountId? OptionalAccount { get; set; }
        public TransactionId Transaction { get; set; } = null!;
        public Sku Sku { get; set; }
        public OrderNumber Number { get; set; }
        public OrderStatus Status { get; set; } = null!;
        public OrderStatus? OptionalStatus { get; set; }
        public Role Role { get; set; } = null!;
        public Size Size { get; set; }
        public Size? OptionalSize { get; set; }
        public DeliveryStatus Delivery { get; set; }
        public Address Address { get; set; }
        public Address? OptionalAddress { get; set; }
        public GeoPoint Location { get; set; }
        public Cash Cash { get; set; }
        public Dollars Dollars { get; set; } = null!;
        public Dollars? OptionalDollars { get; set; }
        public Stay Stay { get; set; }
        public Stay? OptionalStay { get; set; }
        public WorkShiftTime WorkShift { get; set; }
        public Household Household { get; set; } = null!;
        public Parcel Parcel { get; set; }
        public Group Complex { get; set; } = null!;
        public Group Owned { get; set; } = null!;
    }

    public sealed class Group
    {
        public EmailAddress Email { get; set; }
        public MovieRating? Rating { get; set; }
        public Stay Stay { get; set; }
        public List<Sku> Skus { get; set; } = [];
    }

    public sealed class Lists
    {
        public int Id { get; set; }
        public List<EmailAddress> Emails { get; set; } = [];
        public List<EmailAddress?> Gaps { get; set; } = [];
        public IReadOnlyList<LastName>? Names { get; set; }
        public IEnumerable<MovieRating> Ratings { get; set; } = [];
        public OrderStatus[] Statuses { get; set; } = [];
        public List<EmailAddress> Short { get; set; } = [];
        public List<EmailAddress> Converted { get; set; } = [];
        public List<Dollars> Prices { get; set; } = [];
    }

    public sealed class OwnSettings
    {
        public int Id { get; set; }

        [System.ComponentModel.DataAnnotations.MaxLength(77)]
        public EmailAddress AttributeLength { get; set; }

        [Precision(9, 4)]
        public MovieRating AttributePrecision { get; set; }

        [Column(TypeName = "varchar(500)")]
        public EmailAddress AttributeType { get; set; }

        [Unicode(false)]
        public EmailAddress AttributeUnicode { get; set; }

        public EmailAddress Length { get; set; }
        public MovieRating Precision { get; set; }
        public MovieRating Type { get; set; }
        public EmailAddress TypeWithoutSize { get; set; }
        public EmailAddress Converted { get; set; }
    }

    public sealed class ShortKey
    {
        public Sku Id { get; set; }
    }

    public sealed class ConvertedKey
    {
        public CustomerId Id { get; set; }
    }

    public sealed class NumericKey
    {
        public MovieRating Id { get; set; }
    }

    public sealed class References
    {
        public int Id { get; set; }
        public ShortKey? Short { get; set; }
        public Sku? ShortId { get; set; }

        // a foreign key that has no property of its own
        public ConvertedKey? Converted { get; set; }
        public NumericKey? Numeric { get; set; }
    }

    public class UnmappedBase
    {
        public Stay PrivateSetter { get; private set; }
    }

    public sealed class Unmapped : UnmappedBase
    {
        public int Id { get; set; }
        public Stay GetOnly { get; }
        public Stay Computed => PrivateSetter;
        public EmailAddress ComputedEmail => default;
        public IEnumerable<EmailAddress> ComputedEmails => [];
        public Stay Ignored { get; set; }

        [NotMapped]
        public Stay NotMapped { get; set; }
    }

    public sealed class Master
    {
        public CustomerId Id { get; set; }
        public Detail? Detail { get; set; }
    }

    public sealed class Detail
    {
        public CustomerId Id { get; set; }
    }

    public sealed class CompositeKey
    {
        public CustomerId Customer { get; set; }
        public EmailAddress Email { get; set; }
    }

    public sealed class NumberKey
    {
        public OrderNumber Id { get; set; }
    }

    public sealed class NeverGenerated
    {
        public CustomerId Id { get; set; }
    }

    public abstract class Animal
    {
        public CustomerId Id { get; set; }
        public LastName Name { get; set; } = null!;
        public Stay Stay { get; set; }
    }

    public sealed class Dog : Animal
    {
        public Tag Tag { get; set; } = null!;
        public Dollars Price { get; set; } = null!;
    }

    public sealed class Existing
    {
        public CustomerId Id { get; set; }
        public EmailAddress Email { get; set; }
        public MovieRating? Rating { get; set; }
    }

    public sealed class Classes
    {
        public AccountId Id { get; set; } = null!;
        public LastName Name { get; set; } = null!;
    }

    public sealed class Stored
    {
        public CustomerId Id { get; set; }
        public List<EmailAddress> Emails { get; set; } = [];
        public OrderStatus[] Statuses { get; set; } = [];
        public Stay? Stay { get; set; }
    }

    private sealed class ExistingSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder) =>
            modelBuilder.Entity(
                "Primitives.Behavior.Tests.EntityFrameworkModelTests+Existing",
                entity =>
                {
                    entity.Property<Guid>("Id").HasColumnType("uuid");
                    entity.Property<string>("Email").IsRequired().HasColumnType("character varying(320)");
                    entity.Property<decimal?>("Rating").HasColumnType("numeric(18,2)");
                    entity.HasKey("Id");
                    entity.ToTable("Existing");
                }
            );
    }
}

public sealed record ModelSettings(bool Configures, Action<ModelBuilder> Build);

public sealed class ModelContext(DbContextOptions<ModelContext> options, ModelSettings settings) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        if (settings.Configures) configurationBuilder.ConfigureDomainPrimitives();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) => settings.Build(modelBuilder);
}

/// <summary>
///     A model as text: what every property, key and relationship is, with every annotation.
/// </summary>
internal static class ModelText
{
    public static string Describe(IModel model)
    {
        var text = new StringBuilder();
        foreach (var entity in model.GetEntityTypes())
        {
            Describe(text, entity, "");
            foreach (var key in entity.GetKeys()) text.AppendLine($"  {key}");
            foreach (var key in entity.GetForeignKeys()) text.AppendLine($"  {key}");
            foreach (var index in entity.GetIndexes()) text.AppendLine($"  {index}");
        }

        Annotations(text, model, "");
        return text.ToString();
    }

    private static void Describe(StringBuilder text, ITypeBase type, string indent)
    {
        text.AppendLine($"{indent}{type.Name}");
        Annotations(text, type, indent);
        foreach (var property in type.GetProperties())
        {
            var mapping = property.GetRelationalTypeMapping();
            text.AppendLine($"{indent}  {property.Name}: {property.ClrType}, nullable {property.IsNullable}, generated {property.ValueGenerated}");
            text.AppendLine($"{indent}    length {property.GetMaxLength()}, precision {property.GetPrecision()}, scale {property.GetScale()}, unicode {property.IsUnicode()}, fixed {property.IsFixedLength()}");
            text.AppendLine($"{indent}    {property.GetColumnType()} {mapping.GetType()} size {mapping.Size}, precision {mapping.Precision}, scale {mapping.Scale}, unicode {mapping.IsUnicode}, fixed {mapping.IsFixedLength}");
            text.AppendLine($"{indent}    converter {property.GetValueConverter()?.GetType()}, mapping {mapping.Converter?.GetType()}, provider {property.GetProviderClrType()}");
            text.AppendLine($"{indent}    comparers {property.GetValueComparer().GetType()}, {property.GetKeyValueComparer().GetType()}, {property.GetProviderValueComparer().GetType()}");
            Annotations(text, property, indent + "    ");
            if (property.GetElementType() is not { } element) continue;
            text.AppendLine($"{indent}    of {element.ClrType}, nullable {element.IsNullable}, length {element.GetMaxLength()}, converter {element.GetTypeMapping().Converter?.GetType()}, comparer {element.GetValueComparer()?.GetType()}");
            Annotations(text, element, indent + "      ");
        }

        foreach (var property in type.GetComplexProperties())
        {
            text.AppendLine($"{indent}  {property.Name}: complex, nullable {property.IsNullable}, collection {property.IsCollection}");
            Annotations(text, property, indent + "    ");
            Describe(text, property.ComplexType, indent + "    ");
        }
    }

    private static void Annotations(StringBuilder text, IAnnotatable annotatable, string indent)
    {
        foreach (var annotation in annotatable.GetAnnotations()) text.AppendLine($"{indent}  @ {annotation.Name}: {annotation.Value}");
    }
}
