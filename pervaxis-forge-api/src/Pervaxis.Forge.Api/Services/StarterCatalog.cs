/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */
namespace Pervaxis.Forge.Api.Services;
/// <summary>
/// The prints Launch Starter Apps creates, in order (issue #408). The dashboard draws one print step and one
/// deployment step per entry, so a new starter print is a new entry here and nothing else.
/// </summary>
public sealed class StarterCatalog
{
    /// <summary>Press Infra environment the starter apps are provisioned and deployed in.</summary>
    public const string Environment = "dev";

    public IReadOnlyList<StarterPrintDefinition> Prints { get; } =
    [
        new("bff", "BFF (REST API)", "RestApi"),
        new("ui", "UI (Angular)", "Monolithic"),
    ];
}
