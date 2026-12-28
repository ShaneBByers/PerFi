using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PerFi.API.Controllers;
using PerFi.API.Requests;
using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Domain.Entities;
using PerFi.Domain.Results;
using Xunit;

namespace PerFi.Tests.API.Unit;

public sealed class OrderingControllersTests
{
    [Fact]
    public async Task Institutions_GetAll_PreservesDisplayOrderInResponse()
    {
        var institutionService = new RecordingInstitutionService();
        var controller = new InstitutionsController(institutionService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        var result = await controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsAssignableFrom<IEnumerable<PerFi.API.Responses.InstitutionResponse>>(ok.Value);
        var institution = Assert.Single(response);

        Assert.Equal(4, institution.DisplayOrder);
        Assert.Single(institution.Accounts);
        Assert.Equal(9, institution.Accounts[0].DisplayOrder);
    }

    [Fact]
    public async Task Institutions_Reorder_PassesOrderedIdsToService()
    {
        var institutionService = new RecordingInstitutionService();
        var controller = new InstitutionsController(institutionService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        var result = await controller.Reorder(new ReorderInstitutionsRequest([11, 22, 33]));

        Assert.IsType<NoContentResult>(result);
        Assert.NotNull(institutionService.LastReorderCommand);
        Assert.Equal([11, 22, 33], institutionService.LastReorderCommand!.OrderedInstitutionIds);
    }

    private sealed class RecordingInstitutionService : IInstitutionService
    {
        public ReorderInstitutionCommand? LastReorderCommand { get; private set; }

        public Task<IReadOnlyList<Institution>> GetAllInstitutionsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Institution>>([
                new Institution(1, "Alpha Bank", [new Account(9, "Checking", AccountKind.Checking, 1) { DisplayOrder = 9 }])
                {
                    DisplayOrder = 4
                }]);

        public Task<Institution?> GetInstitutionByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult<Institution?>(null);

        public Task<Result<Institution>> CreateInstitutionAsync(CreateInstitutionCommand command, CancellationToken cancellationToken = default)
            => Task.FromResult(Result<Institution>.Failure("Not implemented in test."));

        public Task<Result> UpdateInstitutionAsync(UpdateInstitutionCommand command, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Failure("Not implemented in test."));

        public Task<Result> DeleteInstitutionAsync(int institutionId, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Failure("Not implemented in test."));

        public Task<Result> ReorderInstitutionsAsync(ReorderInstitutionCommand command, CancellationToken cancellationToken = default)
        {
            LastReorderCommand = command;
            return Task.FromResult(Result.Success());
        }
    }
}
