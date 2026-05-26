using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PromoCodeFactory.Core.Abstractions.Repositories;
using PromoCodeFactory.Core.Domain.PromoCodeManagement;
using PromoCodeFactory.WebHost.Controllers;
using PromoCodeFactory.WebHost.Models;
using Xunit;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners
{
    public class SetPartnerPromoCodeLimitAsyncTests
    {
        [Fact]
        public async Task SetPartnerPromoCodeLimitAsync_PartnerNotFound_ReturnsNotFound()
        {
            // Arrange
            var partnerId = Guid.NewGuid();

            var request = new SetPartnerPromoCodeLimitRequestBuilder()
                .WithLimit(10)
                .Build();

            var repositoryMock = new PartnersRepositoryMockBuilder()
                .WithoutPartner(partnerId)
                .Build();

            var controller = CreateController(repositoryMock);

            // Act
            var result = await controller.SetPartnerPromoCodeLimitAsync(partnerId, request);

            // Assert
            result.Should().BeOfType<NotFoundResult>();

            repositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<Partner>()),
                Times.Never);
        }

        [Fact]
        public async Task SetPartnerPromoCodeLimitAsync_PartnerIsNotActive_ReturnsBadRequest()
        {
            // Arrange
            var partner = new PartnerBuilder()
                .Inactive()
                .Build();

            var request = new SetPartnerPromoCodeLimitRequestBuilder()
                .WithLimit(10)
                .Build();

            var repositoryMock = new PartnersRepositoryMockBuilder()
                .WithPartner(partner.Id, partner)
                .Build();

            var controller = CreateController(repositoryMock);

            // Act
            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id, request);

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();

            repositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<Partner>()),
                Times.Never);
        }

        [Fact]
        public async Task SetPartnerPromoCodeLimitAsync_LimitIsLessThanOrEqualToZero_ReturnsBadRequest()
        {
            // Arrange
            var activeLimit = new PartnerPromoCodeLimitBuilder()
                .Active()
                .Build();

            var partner = new PartnerBuilder()
                .WithNumberIssuedPromoCodes(7)
                .WithLimit(activeLimit)
                .Build();

            var request = new SetPartnerPromoCodeLimitRequestBuilder()
                .WithLimit(0)
                .Build();

            var repositoryMock = new PartnersRepositoryMockBuilder()
                .WithPartner(partner.Id, partner)
                .Build();

            var controller = CreateController(repositoryMock);

            // Act
            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id, request);

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();

            partner.NumberIssuedPromoCodes.Should().Be(7);
            activeLimit.CancelDate.Should().BeNull();

            repositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<Partner>()),
                Times.Never);
        }

        [Fact]
        public async Task SetPartnerPromoCodeLimitAsync_PreviousLimitIsActive_ResetsNumberIssuedPromoCodes()
        {
            // Arrange
            var previousLimit = new PartnerPromoCodeLimitBuilder()
                .Active()
                .Build();

            var partner = new PartnerBuilder()
                .WithNumberIssuedPromoCodes(5)
                .WithLimit(previousLimit)
                .Build();

            previousLimit.PartnerId = partner.Id;
            previousLimit.Partner = partner;

            var request = new SetPartnerPromoCodeLimitRequestBuilder()
                .WithLimit(10)
                .Build();

            var repositoryMock = new PartnersRepositoryMockBuilder()
                .WithPartner(partner.Id, partner)
                .Build();

            var controller = CreateController(repositoryMock);

            // Act
            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id, request);

            // Assert
            result.Should().BeOfType<CreatedAtActionResult>();

            partner.NumberIssuedPromoCodes.Should().Be(0);

            repositoryMock.Verify(
                x => x.UpdateAsync(partner),
                Times.Once);
        }

        [Fact]
        public async Task SetPartnerPromoCodeLimitAsync_PreviousLimitIsExpired_DoesNotResetNumberIssuedPromoCodes()
        {
            // Arrange
            var previousLimit = new PartnerPromoCodeLimitBuilder()
                .Expired()
                .Build();

            var partner = new PartnerBuilder()
                .WithNumberIssuedPromoCodes(5)
                .WithLimit(previousLimit)
                .Build();

            previousLimit.PartnerId = partner.Id;
            previousLimit.Partner = partner;

            var request = new SetPartnerPromoCodeLimitRequestBuilder()
                .WithLimit(10)
                .Build();

            var repositoryMock = new PartnersRepositoryMockBuilder()
                .WithPartner(partner.Id, partner)
                .Build();

            var controller = CreateController(repositoryMock);

            // Act
            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id, request);

            // Assert
            result.Should().BeOfType<CreatedAtActionResult>();

            partner.NumberIssuedPromoCodes.Should().Be(5);

            repositoryMock.Verify(
                x => x.UpdateAsync(partner),
                Times.Once);
        }

        [Fact]
        public async Task SetPartnerPromoCodeLimitAsync_PreviousLimitExists_CancelsPreviousLimit()
        {
            // Arrange
            var previousLimit = new PartnerPromoCodeLimitBuilder()
                .Active()
                .Build();

            var partner = new PartnerBuilder()
                .WithLimit(previousLimit)
                .Build();

            previousLimit.PartnerId = partner.Id;
            previousLimit.Partner = partner;

            var request = new SetPartnerPromoCodeLimitRequestBuilder()
                .WithLimit(10)
                .Build();

            var repositoryMock = new PartnersRepositoryMockBuilder()
                .WithPartner(partner.Id, partner)
                .Build();

            var controller = CreateController(repositoryMock);

            // Act
            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id, request);

            // Assert
            result.Should().BeOfType<CreatedAtActionResult>();

            previousLimit.CancelDate.Should().NotBeNull();

            repositoryMock.Verify(
                x => x.UpdateAsync(partner),
                Times.Once);
        }

        [Fact]
        public async Task SetPartnerPromoCodeLimitAsync_ValidRequest_AddsNewLimitToPartner()
        {
            // Arrange
            var partner = new PartnerBuilder()
                .Build();

            var request = new SetPartnerPromoCodeLimitRequestBuilder()
                .WithLimit(15)
                .WithEndDate(DateTime.Now.AddDays(30))
                .Build();

            var repositoryMock = new PartnersRepositoryMockBuilder()
                .WithPartner(partner.Id, partner)
                .Build();

            var controller = CreateController(repositoryMock);

            // Act
            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id, request);

            // Assert
            result.Should().BeOfType<CreatedAtActionResult>();

            partner.PartnerLimits.Should().ContainSingle();

            var newLimit = partner.PartnerLimits.Single();

            newLimit.Limit.Should().Be(request.Limit);
            newLimit.EndDate.Should().Be(request.EndDate);
            newLimit.PartnerId.Should().Be(partner.Id);
            newLimit.Partner.Should().Be(partner);
            newLimit.CreateDate.Should().BeCloseTo(DateTime.Now, TimeSpan.FromSeconds(5));
            newLimit.CancelDate.Should().BeNull();

            repositoryMock.Verify(
                x => x.UpdateAsync(It.Is<Partner>(p =>
                    p.Id == partner.Id &&
                    p.PartnerLimits.Any(l =>
                        l.Limit == request.Limit &&
                        l.EndDate == request.EndDate &&
                        l.PartnerId == partner.Id))),
                Times.Once);
        }

        private static PartnersController CreateController(Mock<IRepository<Partner>> repositoryMock)
        {
            return new PartnersController(repositoryMock.Object);
        }

        private sealed class PartnersRepositoryMockBuilder
        {
            private readonly Mock<IRepository<Partner>> _repositoryMock = new();

            public PartnersRepositoryMockBuilder WithPartner(Guid partnerId, Partner partner)
            {
                _repositoryMock
                    .Setup(x => x.GetByIdAsync(partnerId))
                    .ReturnsAsync(partner);

                return this;
            }

            public PartnersRepositoryMockBuilder WithoutPartner(Guid partnerId)
            {
                _repositoryMock
                    .Setup(x => x.GetByIdAsync(partnerId))
                    .ReturnsAsync((Partner)null);

                return this;
            }

            public Mock<IRepository<Partner>> Build()
            {
                return _repositoryMock;
            }
        }

        private sealed class PartnerBuilder
        {
            private readonly Partner _partner = new()
            {
                Id = Guid.NewGuid(),
                Name = "Test partner",
                IsActive = true,
                NumberIssuedPromoCodes = 0,
                PartnerLimits = new List<PartnerPromoCodeLimit>()
            };

            public PartnerBuilder Inactive()
            {
                _partner.IsActive = false;
                return this;
            }

            public PartnerBuilder WithNumberIssuedPromoCodes(int numberIssuedPromoCodes)
            {
                _partner.NumberIssuedPromoCodes = numberIssuedPromoCodes;
                return this;
            }

            public PartnerBuilder WithLimit(PartnerPromoCodeLimit limit)
            {
                _partner.PartnerLimits.Add(limit);
                return this;
            }

            public Partner Build()
            {
                return _partner;
            }
        }

        private sealed class PartnerPromoCodeLimitBuilder
        {
            private readonly PartnerPromoCodeLimit _limit = new()
            {
                Id = Guid.NewGuid(),
                Limit = 10,
                CreateDate = DateTime.Now.AddDays(-10),
                EndDate = DateTime.Now.AddDays(10),
                CancelDate = null
            };

            public PartnerPromoCodeLimitBuilder Active()
            {
                _limit.EndDate = DateTime.Now.AddDays(10);
                _limit.CancelDate = null;
                return this;
            }

            public PartnerPromoCodeLimitBuilder Expired()
            {
                _limit.EndDate = DateTime.Now.AddDays(-1);
                _limit.CancelDate = null;
                return this;
            }

            public PartnerPromoCodeLimit Build()
            {
                return _limit;
            }
        }

        private sealed class SetPartnerPromoCodeLimitRequestBuilder
        {
            private readonly SetPartnerPromoCodeLimitRequest _request = new()
            {
                Limit = 10,
                EndDate = DateTime.Now.AddDays(30)
            };

            public SetPartnerPromoCodeLimitRequestBuilder WithLimit(int limit)
            {
                _request.Limit = limit;
                return this;
            }

            public SetPartnerPromoCodeLimitRequestBuilder WithEndDate(DateTime endDate)
            {
                _request.EndDate = endDate;
                return this;
            }

            public SetPartnerPromoCodeLimitRequest Build()
            {
                return _request;
            }
        }
    }
}