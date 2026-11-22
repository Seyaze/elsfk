using System.Text;

namespace Tetris.App;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            Console.OutputEncoding = new UTF8Encoding(false);
        }
        catch
        {
            // 某些终端/重定向环境不允许修改编码，不影响游戏运行。
        }

        try
        {
            return App.Run(args);
        }
        catch (Exception ex)
        {
            try
            {
                Console.CursorVisible = true;
            }
            catch
            {
                // 忽略。
            }

            Console.Error.WriteLine("程序发生未处理异常：");
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
}
