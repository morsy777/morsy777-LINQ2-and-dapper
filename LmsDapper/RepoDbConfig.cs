using RepoDb;

namespace LmsDapper;
public static class RepoDbConfig
{
    public static void Initialize()
    {
        GlobalConfiguration.Setup().UseSqlServer();
    }
}