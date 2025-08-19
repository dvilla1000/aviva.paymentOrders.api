using AutoMapper;
using Aviva.PaymentOrders.Application.Adapters;
using Aviva.PaymentOrders.Domain.Entities;
using Moq;

namespace Aviva.PaymentOrders.Test.Unit;

public class AutoMapperTests
{
    private readonly MapperConfiguration _mapperConfiguration;

    public AutoMapperTests()
    {
        _mapperConfiguration = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<MappingProfile>();
            // cfg.CreateMap<SourceModel, DestinationModel>()
            //     .ForMember(dest => dest.FormattedProperty, opt => opt.MapFrom(src => src.OriginalProperty.ToUpper()));
        });
    }

    [Fact]
    public void AutoMapperConfiguration_IsValid()
    {
        _mapperConfiguration.AssertConfigurationIsValid();
    }

    [Fact]
    public void MapProduct_IsValid()
    {
        IMapper mapper = _mapperConfiguration.CreateMapper();
        var dtoProduct = new ProductDTO()
        {
            Id = 1,
            Name = "Producto 1",
            UnitPrice = 1000,
            Description = "Producto 1 Description",
            Status = "Testing"
        };
        var product = mapper.Map<Product>(dtoProduct);
        Assert.NotNull(product);
        Assert.Equal(1, product.Id);
        Assert.NotEmpty(product.Name);
        Assert.NotEmpty(product.Description);
        Assert.NotEmpty(product.Status);
        Assert.True(product.UnitPrice > 0);
    }
}