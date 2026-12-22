using SmartPocket.Domain;
using SmartPocket.Domain.Transactions;

namespace SmartPocket.Tests.Domain.Transactions
{
    public class CategoryTests
    {
        [Fact]
        public void Update_WhenCategoryIsDefault_Throws()
        {
            // Arrange
            var category = new Category("Otros", new Icon("others", "#FFFFFF"), isIncome: false) { IsDefault = true };

            // Act
            var exception = Record.Exception(() => category.Update("Varios", new Icon("others", "#FFFFFF"), isIncome: false));

            // Assert
            Assert.IsType<InvalidOperationException>(exception);
            Assert.Equal("Otros", category.Name);
        }
    }
}
