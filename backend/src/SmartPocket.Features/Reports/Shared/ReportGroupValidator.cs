using FluentValidation;

namespace SmartPocket.Features.Reports.Shared
{
    /// <summary>
    /// Un grupo del desglose: una clase que exista y, si es una categoría, su id.
    /// </summary>
    public class ReportGroupValidator : AbstractValidator<ReportGroup>
    {
        public ReportGroupValidator()
        {
            RuleFor(x => x.Kind)
                .IsInEnum()
                .WithMessage("El grupo tiene que ser una categoría, las transferencias o la tarjeta de crédito.");

            RuleFor(x => x.CategoryId)
                .NotNull()
                .When(x => x.Kind == ReportGroupKind.Category)
                .WithMessage("Elegí una categoría.");
        }
    }
}
