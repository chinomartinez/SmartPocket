using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;

namespace SmartPocket.Features.Shared.Validators
{
    public static class CategoryValidators
    {
        /// <summary>
        /// La categoría es del tipo esperado: ingreso o gasto. Va después de <c>ExistById</c>, con
        /// la cascada detenida, para no sumar este error al de una categoría que no existe.
        /// </summary>
        public static IRuleBuilderOptions<T, int> CategoryOfType<T>(
            this IRuleBuilder<T, int> ruleBuilder,
            IQueryable<Category> categories,
            Func<T, bool> isIncome)
        {
            return ruleBuilder
                .MustAsync((command, categoryId, cancel) =>
                {
                    var expected = isIncome(command);
                    return categories.AnyAsync(x => x.Id == categoryId && x.IsIncome == expected, cancel);
                })
                .WithMessage((command, _) => isIncome(command)
                    ? "La categoría debe ser de ingreso."
                    : "La categoría debe ser de gasto.");
        }
    }
}
