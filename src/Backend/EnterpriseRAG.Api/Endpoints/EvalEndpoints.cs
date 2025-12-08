using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseRAG.Api.Endpoints;

/// <summary>
/// Endpoints for RAG evaluation.
/// </summary>
public static class EvalEndpoints
{
    /// <summary>
    /// Map evaluation endpoints to the web application.
    /// </summary>
    public static void MapEvalEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/eval")
            .WithTags("Evaluation")
            .WithOpenApi();

        group.MapPost("/", RunEvaluationSuite)
            .WithName("RunEvaluationSuite")
            .WithDescription("Run evaluation suite against ground truth test cases")
            .Produces<EvalSummary>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);

        group.MapPost("/single", EvaluateSingle)
            .WithName("EvaluateSingle")
            .WithDescription("Evaluate a single question/answer pair")
            .Produces<EvalResult>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);

        group.MapGet("/ground-truth", GetGroundTruth)
            .WithName("GetGroundTruth")
            .WithDescription("Get the list of ground truth test cases")
            .Produces<List<GroundTruthItem>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
    }

    /// <summary>
    /// Run full evaluation suite against ground truth.
    /// </summary>
    private static async Task<IResult> RunEvaluationSuite(
        [FromBody] EvalSuiteRequest? request,
        IEvaluationService evaluationService,
        IGroundTruthLoader groundTruthLoader,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformation("Starting evaluation suite");

            // Load ground truth from specified path or default
            List<GroundTruthItem> groundTruth;
            if (!string.IsNullOrWhiteSpace(request?.GroundTruthPath))
            {
                groundTruth = await groundTruthLoader.LoadFromPathAsync(
                    request.GroundTruthPath,
                    cancellationToken);
            }
            else
            {
                groundTruth = await groundTruthLoader.LoadAsync(cancellationToken);
            }

            // Run evaluation
            var summary = await evaluationService.RunEvaluationSuiteAsync(
                groundTruth,
                cancellationToken);

            logger.LogInformation(
                "Evaluation suite completed. Pass rate: {PassRate:P1}",
                summary.PassRate);

            return TypedResults.Ok(summary);
        }
        catch (FileNotFoundException ex)
        {
            logger.LogWarning(ex, "Ground truth file not found");
            return TypedResults.Problem(
                title: "Ground truth file not found",
                detail: ex.Message,
                statusCode: StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Invalid ground truth file");
            return TypedResults.Problem(
                title: "Invalid ground truth file",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error running evaluation suite");
            return TypedResults.Problem(
                title: "Evaluation failed",
                detail: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Evaluate a single question/answer pair.
    /// </summary>
    private static async Task<IResult> EvaluateSingle(
        [FromBody] EvalSingleRequest request,
        IEvaluationService evaluationService,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        // Validate request
        if (string.IsNullOrWhiteSpace(request.Question))
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["question"] = ["Question is required"]
                });
        }

        if (string.IsNullOrWhiteSpace(request.ExpectedAnswer))
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["expectedAnswer"] = ["Expected answer is required"]
                });
        }

        if (string.IsNullOrWhiteSpace(request.ActualAnswer))
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["actualAnswer"] = ["Actual answer is required"]
                });
        }

        try
        {
            logger.LogInformation("Evaluating single response");

            var sources = request.Sources ?? new List<SourceDocument>();

            var result = await evaluationService.EvaluateResponseAsync(
                request.Question,
                request.ExpectedAnswer,
                request.ActualAnswer,
                sources,
                cancellationToken);

            logger.LogInformation(
                "Single evaluation complete. Passed: {Passed}",
                result.Passed);

            return TypedResults.Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error evaluating single response");
            return TypedResults.Problem(
                title: "Evaluation failed",
                detail: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Get the list of ground truth test cases.
    /// </summary>
    private static async Task<IResult> GetGroundTruth(
        IGroundTruthLoader groundTruthLoader,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            var groundTruth = await groundTruthLoader.LoadAsync(cancellationToken);
            return TypedResults.Ok(groundTruth);
        }
        catch (FileNotFoundException ex)
        {
            logger.LogWarning(ex, "Ground truth file not found");
            return TypedResults.Problem(
                title: "Ground truth file not found",
                detail: ex.Message,
                statusCode: StatusCodes.Status404NotFound);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error loading ground truth");
            return TypedResults.Problem(
                title: "Failed to load ground truth",
                detail: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
