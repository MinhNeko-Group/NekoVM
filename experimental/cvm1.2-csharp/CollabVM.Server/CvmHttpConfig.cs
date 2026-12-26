namespace CollabVM.Server;

public class CvmHttpConfig {
    public bool Proxying { get; set; }
    public string[]? ProxyAllowedIPs { get; set; }
    public bool RestrictOrigin { get; set; }
    public string[]? AllowedOrigins { get; set; }
}
