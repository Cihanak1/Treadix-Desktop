using FluentValidation;
using Treadix.Domain.Entities;
using Treadix.Domain.Parsing;

namespace Treadix.Application.Validation;

public sealed class BrandValidator : AbstractValidator<Brand>
{
    public BrandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Marka adı zorunludur.").MaximumLength(128);
    }
}

public sealed class SeasonValidator : AbstractValidator<Season>
{
    public SeasonValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Mevsim adı zorunludur.").MaximumLength(64);
    }
}

public sealed class PatternValidator : AbstractValidator<Pattern>
{
    public PatternValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Desen adı zorunludur.").MaximumLength(128);
        RuleFor(x => x.BrandId).GreaterThan(0).WithMessage("Geçerli bir marka seçilmelidir.");
        RuleFor(x => x.SeasonId).GreaterThan(0).WithMessage("Geçerli bir mevsim seçilmelidir.");
    }
}

public sealed class WarehouseValidator : AbstractValidator<Warehouse>
{
    public WarehouseValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage("Depo kodu zorunludur.").MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().WithMessage("Depo adı zorunludur.").MaximumLength(128);
    }
}

public sealed class SupplierValidator : AbstractValidator<Supplier>
{
    public SupplierValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Tedarikçi adı zorunludur.").MaximumLength(128);
        RuleFor(x => x.TaxNumber)
            .NotEmpty().WithMessage("Vergi / TC Kimlik No zorunludur.")
            .Matches(@"^\d{10,11}$").WithMessage("Vergi/TC No 10 veya 11 haneli rakamlardan oluşmalıdır.");
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Geçerli bir e-posta adresi giriniz.");
    }
}

public sealed class CustomerValidator : AbstractValidator<Customer>
{
    public CustomerValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Müşteri adı zorunludur.").MaximumLength(128);
        RuleFor(x => x.TaxNumber)
            .NotEmpty().WithMessage("Vergi / TC Kimlik No zorunludur.")
            .Matches(@"^\d{10,11}$").WithMessage("Vergi/TC No 10 veya 11 haneli rakamlardan oluşmalıdır.");
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Geçerli bir e-posta adresi giriniz.");
    }
}

public sealed class ProductValidator : AbstractValidator<Product>
{
    public ProductValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage("Ürün kodu (SKU) zorunludur.").MaximumLength(64);
        RuleFor(x => x.BrandId).GreaterThan(0).WithMessage("Marka seçilmelidir.");
        RuleFor(x => x.PatternId).GreaterThan(0).WithMessage("Desen seçilmelidir.");
        RuleFor(x => x.SeasonId).GreaterThan(0).WithMessage("Mevsim seçilmelidir.");
        RuleFor(x => x.Width).InclusiveBetween(80, 500).WithMessage("Taban genişliği 80–500 aralığında olmalıdır.");
        RuleFor(x => x.Radius).InclusiveBetween(8m, 30m).WithMessage("Jant çapı 8–30 aralığında olmalıdır.");
        RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.WholesalePrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.SalePrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.VatRate).InclusiveBetween(0, 100);
        RuleFor(x => x.MinimumStock).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Dot).Must(d => DotCodeParser.Parse(d).Ok)
            .When(x => !string.IsNullOrWhiteSpace(x.Dot))
            .WithMessage("Geçersiz DOT kodu (HHYY formatında olmalıdır).");
    }
}
