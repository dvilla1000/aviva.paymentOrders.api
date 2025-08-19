using Aviva.PaymentOrders.Application.Services;
using Aviva.PaymentOrders.Application.Adapters;
using Moq;
using Xunit;
using Aviva.PaymentOrders.Api.Controllers;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Aviva.PaymentOrders.DataInfrastructure.Repositories;
using AutoMapper;
using Aviva.PaymentOrders.DataInfrastructure.ServiceAgents.PaymentOrders;
using Aviva.PaymentOrders.Domain.Entities;
using Aviva.PaymentOrders.Domain.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging;

namespace Aviva.PaymentOrders.Test.Unit;

public class PaymentOrderTest
{

    private readonly MapperConfiguration _mapperConfiguration;
    // private readonly Aviva.PaymentOrders.DataInfrastructure.ServiceAgents.PaymentOrders.PaymentProviderFactory providerFactory;
    // builder.Services.AddScoped<Aviva.PaymentOrders.DataInfrastructure.ServiceAgents.PaymentOrders.IPaymentProviderFactory, Aviva.PaymentOrders.DataInfrastructure.ServiceAgents.PaymentOrders.PaymentProviderFactory>();

    public PaymentOrderTest()
    {
        _mapperConfiguration = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<MappingProfile>();
        });

        // providerFactory.CreatePaymentProvider();
    }

    [Fact]
    public void AutoMapperConfiguration_IsValid()
    {
        _mapperConfiguration.AssertConfigurationIsValid();
    }

    [Fact]
    public async Task AddOrder_ServiceTest()
    {
        // Arrange
        OrderDTO order = new OrderDTO()
        {
            PaymentMethod = "Card",
            Amount = 1400.0,
            // ProviderName = "PagaFacil",
            // Status = "Completed",
            // ProviderRef = "{\"OrderId\":\"testOrderId\",\"Amount\":1400,\"Method\":\"Card\",\"Status\":\"Completed\",\"Fees\":null,\"Products\":null}",
            Products = new List<OrderDetailDTO>()
                {
                    new OrderDetailDTO { ProductId = 1, Quantity = 2, ProductName = "Prod 1", UnitPrice = 400, ProductDescription = "Description 1"},
                    new OrderDetailDTO { ProductId = 2, Quantity = 3, ProductName = "Prod 1", UnitPrice = 200, ProductDescription = "Description 2"}
                }
        };

        var loggerMock = new Mock<ILogger<PagaFacilProvider>>();
        var paymentProviderMock = new Mock<PagaFacilProvider>(new HttpClient(), loggerMock.Object);
        var serviceProviderMock = new Mock<IServiceProvider>();

        // paymentProvider setup
        paymentProviderMock.Setup(sp => sp.ProviderName).Returns("PagaFacil");
        paymentProviderMock.Setup(sp => sp.CreatePaymentOrderAsync(It.IsAny<PaymentOrder>()))
        .ReturnsAsync(new PaymentOrderExternal
        {
            OrderId = "1234567890",
            Amount = order.Amount,
            Method = order.PaymentMethod,
            Status = "Completed"
        });

        //serviceProvider setup
        serviceProviderMock.Setup(sp => sp.GetService(typeof(PagaFacilProvider)))
        .Returns(paymentProviderMock.Object);

        //Mapper setup
        var mockMapper = new Mock<IMapper>();
        mockMapper.Setup(m => m.Map<PaymentOrder>(It.IsAny<OrderDTO>()))
        .Returns((OrderDTO source) => new PaymentOrder
        {
            Id = source.Id,
            PaymentMethod = source.PaymentMethod,
            Amount = source.Amount,
            Status = source.Status ?? String.Empty,
            OrderIdProvider = source.OrderIdProvider ?? string.Empty,
            ProviderName = source.ProviderName ?? string.Empty,
            ProviderRef = source.ProviderRef ?? string.Empty,
            // PaymentOrderDetails =mockMapper.map
        });
        mockMapper.Setup(m => m.Map<OrderDTO>(It.IsAny<PaymentOrder>()))
        .Returns((PaymentOrder source) => new OrderDTO
        { 
            Id = source.Id,
            PaymentMethod = source.PaymentMethod,
            Amount = source.Amount,
            Status = source.Status ?? String.Empty,
            OrderIdProvider = source.OrderIdProvider ?? string.Empty,
            ProviderName = source.ProviderName ?? string.Empty,
            ProviderRef = source.ProviderRef ?? string.Empty,
        });


        var _order = mockMapper.Object.Map<PaymentOrder>(order);

        //factory setup
        var mockFactory = new Mock<IPaymentProviderFactory>();
        mockFactory.Setup(sp => sp.CreatePaymentProvider(It.IsAny<PaymentOrder>()))
            .Returns(paymentProviderMock.Object);

        // IPaymentProviderFactory providerFactory = new PaymentProviderFactory(serviceProviderMock.Object);

        //Repository setup
        Mock<ICRUDRepository<PaymentOrder>> repositoryMock = new Mock<ICRUDRepository<PaymentOrder>>();
        // repositoryMock.Setup(sp => sp.AddAsync(It.IsAny<PaymentOrder>()))
        // .ReturnsAsync(_order);

        repositoryMock.Setup(sp => sp.AddAsync(It.IsAny<PaymentOrder>()))
        .ReturnsAsync((PaymentOrder source)=> new PaymentOrder
        {
            Id = 1,
            PaymentMethod = source.PaymentMethod,
            Status = source.Status,
            ProviderName = source.ProviderName,
            Amount = source.Amount,
            ProviderRef = source.ProviderRef,
            OrderIdProvider = source.OrderIdProvider
        });


        OrderService orderService = new OrderService(
            repositoryMock.Object,
            mockMapper.Object,
            mockFactory.Object
        );

        var mockService = new Mock<OrderService>(repositoryMock.Object,
            mockMapper.Object,
            mockFactory.Object);
        mockService
            .Setup(service => service.AddOrderAsync(It.IsAny<OrderDTO>()))
            .ReturnsAsync((OrderDTO order) => order); // Simulate adding an order


        // Act
        var orderCreated = await orderService.AddOrderAsync(order);

        // var orderCreated = await mockService.Object.AddOrderAsync(order);

        // Assert
        Assert.NotNull(orderCreated);
        var okResult = Assert.IsType<OrderDTO>(orderCreated);
        Assert.True(orderCreated.Id > 0);
        Assert.False(String.IsNullOrEmpty(orderCreated.OrderIdProvider));
        Assert.False(String.IsNullOrEmpty(orderCreated.ProviderName));
        Assert.False(String.IsNullOrEmpty(orderCreated.ProviderRef));
        Assert.Equal("1234567890", orderCreated.OrderIdProvider);
        Assert.Equal("PagaFacil", orderCreated.ProviderName);
        Assert.Equal("Completed", orderCreated.Status);        
        mockMapper.Verify(m => m.Map<PaymentOrder>(order), Times.AtLeastOnce);
    }
}
