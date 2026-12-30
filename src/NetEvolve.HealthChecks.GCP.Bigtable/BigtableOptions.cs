namespace NetEvolve.HealthChecks.GCP.Bigtable;

/// <summary>
/// Options for <see cref="BigtableHealthCheck"/>
/// </summary>
public sealed record BigtableOptions
{
    /// <summary>
    /// Gets or sets the timeout in milliseconds to use when executing tasks against the Bigtable database.
    /// </summary>
    /// <value>
    /// The timeout in milliseconds. Default value is 100 milliseconds.
    /// </value>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets or sets the keyed service name for retrieving the <see cref="Google.Cloud.Bigtable.Admin.V2.BigtableTableAdminClient"/> instance.
    /// </summary>
    /// <value>
    /// The keyed service name, or <see langword="null"/> if using the default service registration.
    /// </value>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the ID of the Google Cloud project that contains the instance. This value is required.
    /// </summary>
    /// <remarks>
    /// Only the project ID, for example <c>my-project</c>, not the resource name of the instance.
    /// </remarks>
    public string? ProjectName { get; set; }

    /// <summary>
    /// Gets or sets the ID of the Bigtable instance whose tables are listed. This value is required.
    /// </summary>
    public string? InstanceId { get; set; }
}
