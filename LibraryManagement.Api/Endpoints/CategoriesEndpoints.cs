using LibraryManagement.Api.DataAccess;
using LibraryManagement.Api.DTOs.Categories;
using LibraryManagement.Api.Entities;
using LibraryManagement.Api.Mapping;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Api.Endpoints;

public static class CategoriesEndpoints
{
  public static void MapCategoriesEndpoints(
this IEndpointRouteBuilder app
  )
  {
    var group = app.MapGroup("/api/categories").WithTags("Categories");

    group.MapGet("/", GetAll);
    group.MapGet("/{id:int}", GetById).WithName("GetCategoryById")
      .ProducesProblem(StatusCodes.Status404NotFound);

    group.MapPost("/", Create)
      .ProducesProblem(StatusCodes.Status400BadRequest)
      .ProducesProblem(StatusCodes.Status409Conflict);

    group.MapPut("/{id:int}", Update)
      .ProducesProblem(StatusCodes.Status400BadRequest)
      .ProducesProblem(StatusCodes.Status404NotFound)
      .ProducesProblem(StatusCodes.Status409Conflict);

    group.MapDelete("/{id:int}", Delete)
    .ProducesProblem(StatusCodes.Status404NotFound);
  }

  private static async Task<Results<NoContent, ProblemHttpResult>> Delete(int id, LibraryDbContext dbContext)
  {
    var categoryToBeDeleted = await dbContext.Categories.FindAsync(id);
    if (categoryToBeDeleted is null)
    {
      return TypedResults.Problem(
        detail: $"A category with Id {id} does not exist",
        statusCode: StatusCodes.Status404NotFound
      );
    }

    dbContext.Categories.Remove(categoryToBeDeleted);
    await dbContext.SaveChangesAsync();

    return TypedResults.NoContent();
  }

  private static async Task<Results<Ok<ReadCategoryDto>, ProblemHttpResult>> Update(int id, UpdateCategoryDto updatedDto, LibraryDbContext dbContext, CategoryMapper mapper)
  {
    if (string.IsNullOrWhiteSpace(updatedDto.Name))
    {
      return TypedResults.Problem(
        detail: "A category Name can not be empty",
        statusCode: StatusCodes.Status400BadRequest
      );
    }

    var existingCategory = await dbContext.Categories.FindAsync(id);

    if (existingCategory is null)
    {
      return TypedResults.Problem(
        detail: $"A category with Id {id} has not been found.",
        statusCode: StatusCodes.Status404NotFound
      );
    }

    if (await dbContext.Categories.AnyAsync(category => category.Id != id && category.Name == updatedDto.Name))
    {
      return TypedResults.Problem(
        detail: $"A category with Name {updatedDto.Name} already exists.",
        statusCode: StatusCodes.Status409Conflict
      );
    }

    // existingCategory.Name = updatedDto.Name;
    mapper.UpdateEntity(updatedDto, existingCategory);

    await dbContext.SaveChangesAsync();
    return TypedResults.Ok(mapper.ToReadDto(existingCategory));
  }

  private static async Task<Results<CreatedAtRoute<ReadCategoryDto>, ProblemHttpResult>> Create(CreateCategoryDto categoryDto, LibraryDbContext dbContext, CategoryMapper mapper)
  {
    if (string.IsNullOrWhiteSpace(categoryDto.Name))
    {
      return TypedResults.Problem(
        detail: $"A category Name can not be emppty.",
        statusCode: StatusCodes.Status400BadRequest);
    }

    if (await dbContext.Categories.AnyAsync(existingCategory => existingCategory.Name == categoryDto.Name))
    {
      return TypedResults.Problem(
        detail: $"A category with Name {categoryDto.Name} already exists.",
        statusCode: StatusCodes.Status409Conflict);
    }

    var category = mapper.ToEntity(categoryDto);

    dbContext.Categories.Add(category);
    await dbContext.SaveChangesAsync();

    var readDto = mapper.ToReadDto(category);

    return TypedResults.CreatedAtRoute(readDto, "GetCategoryById", new { Id = category.Id });
  }

  private static async Task<Results<Ok<ReadCategoryDto>, ProblemHttpResult>> GetById(int id, LibraryDbContext dbContext, CategoryMapper mapper)
  {
    var category = await dbContext.Categories.FindAsync(id);

    if (category is null)
    {
      return TypedResults.Problem(
        detail: $"A category with Id {id} does not exist.",
        statusCode: StatusCodes.Status404NotFound);
    }

    return TypedResults.Ok(mapper.ToReadDto(category));
  }

  private static async Task<Ok<List<ReadCategoryDto>>> GetAll(LibraryDbContext dbContext, CategoryMapper mapper)
  {
    var categories = await dbContext.Categories.ToListAsync();

    var readDtos = categories.Select(mapper.ToReadDto).ToList();

    return TypedResults.Ok(readDtos);
  }
}