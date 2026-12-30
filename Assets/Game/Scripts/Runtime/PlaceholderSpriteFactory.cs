using UnityEngine; // 引入 Texture2D、Sprite、Rect 和 Vector2，用于运行时生成占位贴图。

namespace CasualGame // 使用项目命名空间，保持与项目整体架构一致。
{
    // 占位贴图工厂：在正式美术就位前，用代码画出简单图形，保证任何空的美术槽位都能立刻显示。
    // 一旦在 Inspector 里给槽位指定了正式图片，占位图就不再被使用，替换美术不需要改任何代码。
    internal static class PlaceholderSpriteFactory // 静态工厂，全游戏共享一份缓存。
    {
        private static Sprite tileBackground; // 缓存格子底图，只画一次。
        private static Sprite pipeHub; // 缓存管道中心接头图。
        private static Sprite pipeArm; // 缓存管道支管图。
        private static Sprite circle; // 缓存圆形图，出发地台和 OC 身体共用。
        private static Sprite house; // 缓存终点小屋图。

        public static Sprite TileBackground => Get(ref tileBackground, DrawTileBackground); // 格子底图入口。
        public static Sprite PipeHub => Get(ref pipeHub, DrawPipeHub); // 中心接头图入口。
        public static Sprite PipeArm => Get(ref pipeArm, DrawPipeArm); // 支管图入口。
        public static Sprite Circle => Get(ref circle, DrawCircle); // 圆形图入口。
        public static Sprite House => Get(ref house, DrawHouse); // 小屋图入口。

        private static Sprite Get(ref Sprite cache, System.Action<Color32[]> draw) // 缓存式获取：第一次调用时画出来，之后直接复用。
        {
            if (cache != null) // 已经画过了。
            {
                return cache; // 直接返回缓存。
            }

            const int size = 128; // 占位图统一用 128 x 128 像素，够清晰且省内存。
            Color32[] pixels = new Color32[size * size]; // 申请像素缓冲，默认全透明。
            draw(pixels); // 调用具体画法填充像素。
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false); // 创建贴图，关闭 mipmap 省内存。
            texture.SetPixels32(pixels); // 把像素写入贴图。
            texture.Apply(); // 提交到 GPU。
            cache = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size); // 中心点作为轴心，128 像素对应 1 个世界单位。
            return cache; // 返回画好的精灵图。
        }

        private static void DrawTileBackground(Color32[] pixels) // 画格子底图：圆角方块，外面透明露出棋盘背景。
        {
            FillRoundedRect(pixels, 4f, new Color32(214, 224, 238, 255)); // 圆角半径 4 像素的浅色底。
            OutlineRoundedRect(pixels, 4f, 3, new Color32(160, 178, 205, 255)); // 描一圈边框，格子之间看起来更分明。
        }

        private static void DrawPipeHub(Color32[] pixels) // 画管道中心接头：白色圆块，颜色由 SpriteRenderer 染色。
        {
            FillCircle(pixels, 64f, 64f, 30f, new Color32(255, 255, 255, 255)); // 实心圆。
            OutlineCircle(pixels, 64f, 64f, 30f, 4, new Color32(205, 205, 205, 255)); // 灰色轮廓增加层次。
        }

        private static void DrawPipeArm(Color32[] pixels) // 画管道支管：从中心向上伸的圆头长条。
        {
            for (int y = 0; y <= 64; y++) // 下半段是直条，从贴图底边（格子中心）画到中点。
            {
                for (int x = 40; x <= 88; x++) // 横向 48 像素宽。
                {
                    SetPixel(pixels, x, y, new Color32(255, 255, 255, 255)); // 填白色。
                }
            }

            FillCircle(pixels, 64f, 64f, 24f, new Color32(255, 255, 255, 255)); // 上半段用圆头收尾，像一根圆管。
        }

        private static void DrawCircle(Color32[] pixels) // 画通用圆形：地台和角色身体共用，靠染色区分。
        {
            FillCircle(pixels, 64f, 64f, 58f, new Color32(255, 255, 255, 255)); // 大白圆。
            OutlineCircle(pixels, 64f, 64f, 58f, 5, new Color32(190, 190, 190, 255)); // 灰色轮廓。
        }

        private static void DrawHouse(Color32[] pixels) // 画终点小屋：方身体加三角屋顶。
        {
            for (int y = 4; y <= 66; y++) // 房屋主体方块。
            {
                for (int x = 28; x <= 100; x++) // 横向范围。
                {
                    SetPixel(pixels, x, y, new Color32(255, 255, 255, 255)); // 填白色，由渲染器染成暖黄色。
                }
            }

            for (int y = 66; y <= 116; y++) // 三角屋顶。
            {
                float halfWidth = (116f - y) / 50f * 44f; // 越往上越窄，收成一个尖。

                for (int x = 0; x < 128; x++) // 遍历整行。
                {
                    if (Mathf.Abs(x - 64f) <= halfWidth) // 落在三角形内的像素。
                    {
                        SetPixel(pixels, x, y, new Color32(255, 255, 255, 255)); // 填白色，染成红瓦色。
                    }
                }
            }

            for (int x = 28; x <= 100; x++) // 给房身描底边和两侧边。
            {
                SetPixel(pixels, x, 4, new Color32(190, 190, 190, 255)); // 底边。
                SetPixel(pixels, x, 66, new Color32(190, 190, 190, 255)); // 屋檐线。
            }

            for (int y = 4; y <= 66; y++) // 两侧竖边。
            {
                SetPixel(pixels, 28, y, new Color32(190, 190, 190, 255)); // 左边。
                SetPixel(pixels, 100, y, new Color32(190, 190, 190, 255)); // 右边。
            }
        }

        private static void FillRoundedRect(Color32[] pixels, float radius, Color32 color) // 填充圆角矩形，矩形外的像素保持透明。
        {
            for (int y = 0; y < 128; y++) // 遍历所有行。
            {
                for (int x = 0; x < 128; x++) // 遍历所有列。
                {
                    if (IsInsideRoundedRect(x, y, radius)) // 判断像素是否在圆角矩形内。
                    {
                        SetPixel(pixels, x, y, color); // 在内部就填色。
                    }
                }
            }
        }

        private static void OutlineRoundedRect(Color32[] pixels, float radius, int thickness, Color32 color) // 沿圆角矩形内边缘描边。
        {
            for (int y = 0; y < 128; y++) // 遍历所有行。
            {
                for (int x = 0; x < 128; x++) // 遍历所有列。
                {
                    if (!IsInsideRoundedRect(x, y, radius)) // 外面的像素不需要处理。
                    {
                        continue; // 跳过。
                    }

                    bool touchesOutside = !IsInsideRoundedRect(x + 1, y, radius) // 右邻居在界外。
                        || !IsInsideRoundedRect(x - 1, y, radius) // 左邻居在界外。
                        || !IsInsideRoundedRect(x, y + 1, radius) // 上邻居在界外。
                        || !IsInsideRoundedRect(x, y - 1, radius); // 下邻居在界外。

                    if (touchesOutside) // 贴着边界的像素。
                    {
                        SetPixel(pixels, x, y, color); // 描成边框色。
                    }
                }
            }
        }

        private static bool IsInsideRoundedRect(int x, int y, float radius) // 判断点是否在 128 见方的圆角矩形内。
        {
            float qx = Mathf.Abs(x - 63.5f) - (63.5f - radius); // 到去掉圆角后的核心矩形的横向超出量。
            float qy = Mathf.Abs(y - 63.5f) - (63.5f - radius); // 纵向超出量。

            if (qx <= 0f || qy <= 0f) // 至少在某个方向落在核心矩形内。
            {
                return true; // 属于直边部分。
            }

            return qx * qx + qy * qy <= radius * radius; // 角落区域按圆弧判断。
        }

        private static void FillCircle(Color32[] pixels, float centerX, float centerY, float radius, Color32 color) // 填充圆形区域。
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(centerX - radius)); // 包围盒左界。
            int maxX = Mathf.Min(127, Mathf.CeilToInt(centerX + radius)); // 包围盒右界。
            int minY = Mathf.Max(0, Mathf.FloorToInt(centerY - radius)); // 包围盒下界。
            int maxY = Mathf.Min(127, Mathf.CeilToInt(centerY + radius)); // 包围盒上界。

            for (int y = minY; y <= maxY; y++) // 遍历包围盒行。
            {
                for (int x = minX; x <= maxX; x++) // 遍历包围盒列。
                {
                    float dx = x - centerX; // 横向距离。
                    float dy = y - centerY; // 纵向距离。

                    if (dx * dx + dy * dy <= radius * radius) // 距离不超过半径。
                    {
                        SetPixel(pixels, x, y, color); // 填色。
                    }
                }
            }
        }

        private static void OutlineCircle(Color32[] pixels, float centerX, float centerY, float radius, int thickness, Color32 color) // 沿圆内边缘描边。
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(centerX - radius)); // 包围盒左界。
            int maxX = Mathf.Min(127, Mathf.CeilToInt(centerX + radius)); // 包围盒右界。
            int minY = Mathf.Max(0, Mathf.FloorToInt(centerY - radius)); // 包围盒下界。
            int maxY = Mathf.Min(127, Mathf.CeilToInt(centerY + radius)); // 包围盒上界。

            for (int y = minY; y <= maxY; y++) // 遍历包围盒行。
            {
                for (int x = minX; x <= maxX; x++) // 遍历包围盒列。
                {
                    float dx = x - centerX; // 横向距离。
                    float dy = y - centerY; // 纵向距离。
                    float distance = Mathf.Sqrt(dx * dx + dy * dy); // 实际距离。

                    if (distance <= radius && distance > radius - thickness) // 只处理贴边的像素环。
                    {
                        SetPixel(pixels, x, y, color); // 描成边框色。
                    }
                }
            }
        }

        private static void SetPixel(Color32[] pixels, int x, int y, Color32 color) // 写单个像素，带边界保护。
        {
            if (x < 0 || x > 127 || y < 0 || y > 127) // 越界检查。
            {
                return; // 越界直接忽略。
            }

            pixels[y * 128 + x] = color; // 按行优先写入。
        }
    }
}
