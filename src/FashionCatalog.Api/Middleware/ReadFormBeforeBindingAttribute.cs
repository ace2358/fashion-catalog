using Microsoft.AspNetCore.Mvc.Filters;

namespace FashionCatalog.Api.Middleware;

/// <summary>
/// Reads a multipart form before model binding. If the body is over the action's [RequestSizeLimit], the server
/// throws a 413 BadHttpRequestException here, which GlobalExceptionHandler returns as "request.too_large".
/// Without this, MVC's model binding catches the error and turns it into a 400 with an internal message.
/// (Resource filters run before model binding; the size-limit attribute runs earlier still.)
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ReadFormBeforeBindingAttribute : Attribute, IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        if (request.HasFormContentType)
        {
            await request.ReadFormAsync(context.HttpContext.RequestAborted);
        }

        await next();
    }
}
