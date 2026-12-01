// Project-wide global using directives for LowlandTech.TinyTools.Tests.
//
// The project references for src/api, src/app and src/frontend are conditioned on HostSpecs, so any import that
// depends on one of them - directly or through the assemblies they bring in transitively - is gated on the same
// symbol. Without this, a HostSpecs=false build (what CI runs) loses those assemblies and every one of their
// namespaces becomes a compile error here.
global using Bunit;
global using ExecutionContext = LowlandTech.TinyTools.ExecutionContext;
global using FluentAssertions;
global using Humanizer;
global using LowlandTech;
global using LowlandTech.TinyTools;
global using LowlandTech.TinyTools.Core.Abstractions;
global using LowlandTech.TinyTools.Core.Entities;
global using LowlandTech.TinyTools.Generators;
global using LowlandTech.TinyTools.LanguageServer;
global using LowlandTech.TinyTools.Packs;
global using LowlandTech.TinyTools.Playground;
global using LowlandTech.TinyTools.Rendering;
global using LowlandTech.TinyTools.Testing;
global using LowlandTech.TinyTools.Tests.Infrastructure;
global using LowlandTech.TinyTools.Tests.Shared.Examples;
global using LowlandTech.TinyTools.Tests.Shared.Fakes;
global using LowlandTech.TinyTools.Workflows;
global using Microsoft.AspNetCore.Components;
global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.Diagnostics;
global using Microsoft.CodeAnalysis.Text;
global using Microsoft.Extensions.DependencyInjection;
global using RazorLight;
global using RazorLight.Caching;
global using System.Collections;
global using System.Collections.Immutable;
global using System.Diagnostics;
global using System.Globalization;
global using System.IO.Compression;
global using System.Reflection;
global using System.Text;
global using System.Text.Json;
global using System.Text.Json.Nodes;
global using System.Text.Json.Serialization;
global using System.Text.RegularExpressions;
global using Xunit;

#if HOST_SPECS
global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Routing;
// Provided by src/api, src/app or src/frontend, or transitively through them.
global using LowlandTech.Core.Plugins;
global using LowlandTech.Plugins;
global using LowlandTech.TinyTools.Api.Authorization;
global using LowlandTech.TinyTools.Api.Domain;
global using LowlandTech.TinyTools.Api.Endpoints;
global using LowlandTech.TinyTools.Api.Plugins;
global using LowlandTech.TinyTools.Frontend;
global using LowlandTech.TinyTools.Frontend.Features.Templates;
global using LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;
global using LowlandTech.TinyTools.Frontend.Features.Workflows;
global using LowlandTech.TinyTools.Frontend.Services.Http;
global using LowlandTech.TinyTools.Tests.SPEC3315.Server.US02.TemplateApi;
global using LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage.UseCases;
global using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US01.EndpointProtection;
global using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US12.ApiHome.UseCases;
global using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace;
global using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace.UseCases;
global using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US14.HomeJourney.Hosting;
global using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US14.HomeJourney.UseCases;
global using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
global using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
global using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US16.WorkitemsLayout.UseCases;
global using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.Hosting.Server;
global using Microsoft.AspNetCore.Hosting.Server.Features;
global using Microsoft.AspNetCore.Mvc.Testing;
global using Microsoft.Data.Sqlite;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Playwright;
global using System.Net;
global using System.Net.Http;
global using System.Net.Http.Json;
#endif
