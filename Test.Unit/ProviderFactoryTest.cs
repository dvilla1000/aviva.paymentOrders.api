using System.Threading.Tasks;
using Aviva.PaymentOrders.DataInfrastructure.ServiceAgents.PaymentOrders;
using Aviva.PaymentOrders.Domain.Entities;
using Castle.Components.DictionaryAdapter.Xml;
using Castle.Core.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Aviva.PaymentOrders.Test.Unit;

public class ProviderFactoryTest
{

    private readonly Mock<IServiceProvider> serviceProviderMock;
    private IPaymentProviderFactory providerFactory;
    // private Mock<ILogger<IPaymentProvider>> loggerMock;

    public ProviderFactoryTest()
    {
        serviceProviderMock = new Mock<IServiceProvider>();
    }

    [Fact]
    public void CreateProviderPagoFacil()
    {
        //Arrange
        var loggerMock = new Mock<ILogger<PagaFacilProvider>>();
        var pagaFacilMock = new Mock<PagaFacilProvider>(new HttpClient(), loggerMock.Object);

        pagaFacilMock.Setup(sp => sp.ProviderName).Returns("PagaFacil");

        serviceProviderMock.Setup(sp => sp.GetService(typeof(PagaFacilProvider)))
            .Returns(pagaFacilMock.Object);

        providerFactory = new PaymentProviderFactory(serviceProviderMock.Object);
        PaymentOrder order = new PaymentOrder()
        {
            PaymentMethod = "cash",
            Amount = 1000
        };

        //Act
        var providerConcrete = providerFactory.CreatePaymentProvider(order);

        //Assert
        Assert.NotNull(providerConcrete);
        Assert.Equal("PagaFacil", providerConcrete.ProviderName);
    }

    [Fact]
    public void CreateProviderCazaPagos()
    {
        //Arrange
        var loggerMock = new Mock<ILogger<CazaPagosProvider>>();
        var providerMock = new Mock<CazaPagosProvider>(new HttpClient(), loggerMock.Object);

        providerMock.Setup(sp => sp.ProviderName).Returns("CazaPagos");

        serviceProviderMock.Setup(sp => sp.GetService(typeof(CazaPagosProvider)))
        .Returns(providerMock.Object);

        providerFactory = new PaymentProviderFactory(serviceProviderMock.Object);
        PaymentOrder order = new PaymentOrder()
        {
            PaymentMethod = "card",
            Amount = 6000
        };

        //Act
        var providerConcrete = providerFactory.CreatePaymentProvider(order);

        //Assert
        Assert.NotNull(providerConcrete);
        Assert.Equal("CazaPagos", providerConcrete.ProviderName);
    }

    [Fact]
    public async Task CreatePaymentOrderAsync_IsValid()
    {
        var loggerMock = new Mock<ILogger<CazaPagosProvider>>();
        var providerMock = new Mock<CazaPagosProvider>(new HttpClient(), loggerMock.Object);

        providerMock.Setup(sp => sp.CreatePaymentOrderAsync(It.IsAny<PaymentOrder>()))
            .ReturnsAsync(new PaymentOrderExternal
            {
                OrderId = "1234567890",
                Amount = 6000.00,
                Status = "Completed"
            });

        serviceProviderMock.Setup(sp => sp.GetService(typeof(CazaPagosProvider)))
            .Returns(providerMock.Object);

        // providerFactory = new PaymentProviderFactory(serviceProviderMock.Object);
        //factory setup
        var mockFactory = new Mock<IPaymentProviderFactory>();
        mockFactory.Setup(sp => sp.CreatePaymentProvider(It.IsAny<PaymentOrder>()))
            .Returns(providerMock.Object);

        PaymentOrder order = new PaymentOrder()
        {
            PaymentMethod = "card",
            Amount = 6000
        };

        //Act        
        var providerConcrete = mockFactory.Object.CreatePaymentProvider(order);
        var orderExternal = await providerMock.Object.CreatePaymentOrderAsync(order);
        // var orderExternal = await providerConcrete.CreatePaymentOrderAsync(order);
        //Assert
        Assert.NotNull(providerConcrete);
        Assert.NotNull(orderExternal);
        Assert.False(String.IsNullOrEmpty(orderExternal.OrderId));
        Assert.Equal("Completed", orderExternal.Status);
        Assert.True(orderExternal.Amount > 0);
    }


    [Fact]
    public async Task GetAllPaymentOrderAsync_IsValid()
    {
        var loggerMock = new Mock<ILogger<CazaPagosProvider>>();
        var providerMock = new Mock<CazaPagosProvider>(new HttpClient(), loggerMock.Object);

        // providerMock.Setup(sp => sp.ProviderName).Returns("CazaPagos");
        providerMock.Setup(sp => sp.GetAllPaymentOrdersAsync())
            .ReturnsAsync(new List<PaymentOrderExternal>()
            {
                new PaymentOrderExternal{ OrderId = "1234567890", Amount = 500.00, Method = "cash", Status = "Completed" },
                new PaymentOrderExternal{ OrderId = "2345678901", Amount = 1000.00, Method = "card", Status = "Completed" },
                new PaymentOrderExternal{ OrderId = "3456789012", Amount = 1500.00, Method = "cash", Status = "Canceled" },
                new PaymentOrderExternal{ OrderId = "4567890123", Amount = 500.00, Method = "cash", Status = "Pending" }
            });

        serviceProviderMock.Setup(sp => sp.GetService(typeof(CazaPagosProvider)))
            .Returns(providerMock.Object);

        //factory setup
        var mockFactory = new Mock<IPaymentProviderFactory>();
        mockFactory.Setup(sp => sp.CreatePaymentProvider(It.IsAny<PaymentOrder>()))
            .Returns(providerMock.Object);

        PaymentOrder order = new PaymentOrder()
        {
            PaymentMethod = "card",
            Amount = 6000
        };

        //Act
        var providerConcrete = mockFactory.Object.CreatePaymentProvider(order);
        var data = await providerConcrete.GetAllPaymentOrdersAsync();
        //Assert
        Assert.NotNull(providerConcrete);
        Assert.NotNull(data);
        Assert.True(data.Count() > 0);
    }

}