using UnityEngine; // 引入 Unity 基础功能，让脚本可以使用 MonoBehaviour、SerializeField、Transform 和色彩定义。

namespace CasualGame // 使用项目命名空间，避免和其他代码中的同名类冲突。
{
    public sealed class PipeCell : MonoBehaviour // 定义代表单个水管格子的组件，挂载到 PipeCell 预制体上。
    {
        [SerializeField] private PipeShape pipeShape = PipeShape.Straight; // 保存水管基础形状，后续关卡数据会设置这个值。
        [SerializeField] private int maxRotations = 3; // 保存这个格子最多允许被点击旋转的次数。
        [SerializeField] private float rotationAngle = 90f; // 保存每次点击要旋转的角度。
        [SerializeField] private Sprite tileBackgroundSprite; // 格子底图槽位：留空时使用占位图，替换美术只需在这里拖入新图。
        [SerializeField] private Sprite pipeHubSprite; // 管道中心接头图槽位：留空时使用占位图。
        [SerializeField] private Sprite pipeArmSprite; // 管道支管图槽位：留空时使用占位图。
        [SerializeField] private Color defaultPipeColor = new Color(0.35f, 0.65f, 0.95f); // 常规状态下管道的淡蓝底色，可在 Inspector 调整。
        [SerializeField] private Color connectedPipeColor = new Color(0.1f, 1f, 0.4f); // 通路连通时的翠绿高亮色，可在 Inspector 调整。

        private int rotationCount; // 记录当前格子已经被玩家点击旋转了多少次。
        private int rotationSteps; // 记录当前格子相对初始方向顺时针转过多少个九十度。
        private int initialRotationSteps; // 记录本关开始时这一格的朝向，重置关卡时要回到这个值而不是固定回到零度。
        private bool isLocked; // 标记格子当前是否处于锁定状态，例如角色正在通行时禁止旋转。
        private bool isConnected; // 标记本格是否处于已连通高亮状态。

        private GameObject tileBackground; // 保存格子底图的视觉对象。
        private GameObject armUp; // 保存上方管道支管的视觉对象。
        private GameObject armDown; // 保存下方管道支管的视觉对象。
        private GameObject armLeft; // 保存左方管道支管的视觉对象。
        private GameObject armRight; // 保存右方管道支管的视觉对象。
        private GameObject centerHub; // 保存管道中心连接处的视觉对象。

        public int RotationCount => rotationCount; // 对外提供已用旋转次数，后续 UI 可以显示剩余次数。
        public PipeShape Shape => pipeShape; // 对外提供当前水管形状，路线检测需要读取它。
        public bool IsLocked => isLocked; // 对外提供当前格子是否被锁定。

        private void Awake() // 在组件唤醒时初始化碰撞体和视觉结构。
        {
            EnsureCollider(); // 确保根节点拥有合法的盒状碰撞体，以便响应鼠标点击。
            EnsureVisuals(); // 确保格子底图与管道各方向的支管对象已经准备好。
        }

        private void OnMouseDown() // 当鼠标点击到格子的碰撞体时，Unity 会自动调用这个方法。
        {
            if (isLocked) // 如果当前棋盘已被锁定，则忽略玩家的点击操作。
            {
                return; // 直接返回，不执行任何旋转逻辑。
            }

            RotateClockwise(); // 把鼠标点击交给旋转方法处理。
        }

        public bool RotateClockwise() // 尝试让水管顺时针旋转一次，并把是否成功旋转告诉调用方。
        {
            if (isLocked) // 检查当前是否已被锁定。
            {
                return false; // 锁定状态下禁止旋转，返回失败。
            }

            if (rotationCount >= maxRotations) // 如果已经达到最大旋转次数，就不再允许继续旋转。
            {
                return false; // 返回失败结果。
            }

            rotationCount++; // 先记录玩家本次使用了一次旋转机会。
            rotationSteps = (rotationSteps + 1) % 4; // 把方向推进九十度，并让数值始终保持在零到三之间。
            ApplyRotation(); // 将记录的方向同步到场景中水管物体的可见旋转。
            return true; // 返回成功结果。
        }

        public void Configure(PipeShape newShape, int startingRotationSteps, int rotationBudget) // 根据关卡数据设置水管形状、初始朝向和本关允许的旋转次数上限。
        {
            pipeShape = newShape; // 保存本格需要使用的水管形状。
            maxRotations = Mathf.Max(0, rotationBudget); // 采用关卡指定的旋转次数上限，负数按零处理。
            rotationCount = 0; // 新关卡开始时清空玩家已经使用的旋转次数。
            initialRotationSteps = NormalizeRotationSteps(startingRotationSteps); // 记住本关的初始朝向，重置关卡时要回到这里。
            rotationSteps = initialRotationSteps; // 当前朝向先和初始朝向保持一致。
            EnsureVisuals(); // 确保底图与支管对象已创建。
            UpdateOpeningsVisual(); // 根据基础形状激活对应的支管物体。
            ApplyRotation(); // 立即把初始方向显示到场景里。
            SetConnected(false); // 重置为未激活的默认色彩。
        }

        public void SetLocked(bool locked) // 提供设置锁定状态的接口。
        {
            isLocked = locked; // 存储传入的锁定状态。
        }

        public void SetConnected(bool connected) // 设置当前管道是否处于通路高亮状态。
        {
            isConnected = connected; // 更新当前连通标记。
            Color targetColor = connected ? connectedPipeColor : defaultPipeColor; // 根据连通状态选择高亮色或默认色。
            ApplyColorToVisuals(targetColor); // 把目标颜色应用到中心接头和各个支管。
        }

        public bool HasOpening(PipeDirection worldDirection) // 判断水管旋转后是否在指定世界方向拥有出口。
        {
            return PipeShapeUtility.HasOpening(pipeShape, rotationSteps, worldDirection); // 直接复用统一的管型规则，保证和关卡校验器算出来的结果完全一致。
        }

        public void ResetRotation() // 提供重置方法，重新开始关卡时可以调用它。
        {
            rotationCount = 0; // 把已经使用的旋转次数清零。
            rotationSteps = initialRotationSteps; // 回到关卡数据里规定的初始朝向，而不是固定回到零度。
            isLocked = false; // 解除锁定状态。
            ApplyRotation(); // 把重置后的方向显示到场景里。
            SetConnected(false); // 恢复默认管道颜色。
        }

        private void ApplyRotation() // 根据当前记录的方向更新 Unity Transform。
        {
            float zAngle = -rotationSteps * rotationAngle; // 负数 Z 轴角度表示从屏幕视角顺时针旋转。
            transform.localRotation = Quaternion.Euler(0f, 0f, zAngle); // 直接设置角度，避免多次累积旋转产生误差。
        }

        private void EnsureCollider() // 确保根节点拥有盒状碰撞体。
        {
            BoxCollider box = GetComponent<BoxCollider>(); // 尝试获取根节点的 BoxCollider。

            if (box == null) // 如果根节点还没有盒状碰撞体。
            {
                box = gameObject.AddComponent<BoxCollider>(); // 自动添加一个 BoxCollider。
            }

            box.size = new Vector3(1f, 1f, 0.2f); // 设置适配格子尺寸的碰撞盒大小。
            box.center = Vector3.zero; // 让碰撞中心对齐格子中心。
        }

        private void EnsureVisuals() // 检查并构建格子底图与完整的管道支管结构，全部使用 SpriteRenderer。
        {
            if (centerHub != null && armUp != null) // 如果支管对象已经存在，则无需重复构建。
            {
                return; // 直接返回现有结构。
            }

            Renderer rootRenderer = GetComponent<Renderer>(); // 获取预制体根节点上的旧网格渲染器。

            if (rootRenderer != null) // 如果根节点还挂着旧的 Quad 网格。
            {
                rootRenderer.enabled = false; // 隐藏旧网格，改由 Sprite 子节点负责显示。
            }

            Transform existingMarker = transform.Find("DirectionMarker"); // 查找预制体自带的旧方向标记。

            if (existingMarker != null) // 如果找到了旧的 DirectionMarker。
            {
                existingMarker.gameObject.SetActive(false); // 停用旧标记，避免和新的支管系统重叠。
            }

            Sprite background = tileBackgroundSprite != null ? tileBackgroundSprite : PlaceholderSpriteFactory.TileBackground; // 底图槽位为空时使用占位图。
            tileBackground = CreateOrGetVisual("TileBackground", background, -1, new Vector3(0.95f, 0.95f, 1f), new Vector3(0f, 0f, 0.1f), 0f); // 创建略微缩小的格子底图，放在最底层。

            Sprite hub = pipeHubSprite != null ? pipeHubSprite : PlaceholderSpriteFactory.PipeHub; // 接头图槽位为空时使用占位图。
            Sprite arm = pipeArmSprite != null ? pipeArmSprite : PlaceholderSpriteFactory.PipeArm; // 支管图槽位为空时使用占位图。
            centerHub = CreateOrGetVisual("Arm_Center", hub, 1, new Vector3(0.4f, 0.4f, 1f), Vector3.zero, 0f); // 创建中央接头，盖在支管交叉处上方。
            armUp = CreateOrGetVisual("Arm_Up", arm, 0, new Vector3(0.3f, 0.65f, 1f), new Vector3(0f, 0.325f, 0f), 0f); // 创建上支管。
            armDown = CreateOrGetVisual("Arm_Down", arm, 0, new Vector3(0.3f, 0.65f, 1f), new Vector3(0f, -0.325f, 0f), 180f); // 创建下支管，占位图旋转半圈朝下。
            armLeft = CreateOrGetVisual("Arm_Left", arm, 0, new Vector3(0.65f, 0.3f, 1f), new Vector3(-0.325f, 0f, 0f), 90f); // 创建左支管，占位图横过来朝左。
            armRight = CreateOrGetVisual("Arm_Right", arm, 0, new Vector3(0.65f, 0.3f, 1f), new Vector3(0.325f, 0f, 0f), -90f); // 创建右支管，占位图横过来朝右。
        }

        private GameObject CreateOrGetVisual(string childName, Sprite sprite, int sortingOrder, Vector3 localScale, Vector3 localPos, float zAngle) // 创建或复用指定名称的 Sprite 子节点。
        {
            Transform existing = transform.Find(childName); // 尝试查找场景中已存在的同名子物体。
            GameObject child; // 声明子物体引用。

            if (existing != null) // 如果已经存在该子物体。
            {
                child = existing.gameObject; // 复用它，保留预制体里可能已有的正式美术。
            }
            else // 不存在才新建。
            {
                child = new GameObject(childName); // 创建子物体。
                child.transform.SetParent(transform, false); // 将其设置为当前格子的子节点。
            }

            child.transform.localPosition = localPos; // 设置子物体在本格局部的摆放坐标。
            child.transform.localScale = localScale; // 设置子物体的显示尺寸。
            child.transform.localRotation = Quaternion.Euler(0f, 0f, zAngle); // 应用子物体自身的朝向。
            SpriteRenderer renderer = child.GetComponent<SpriteRenderer>(); // 获取或添加 SpriteRenderer。

            if (renderer == null) // 如果没有精灵渲染器。
            {
                renderer = child.AddComponent<SpriteRenderer>(); // 自动添加一个。
            }

            if (renderer.sprite == null) // 只在槽位为空时填占位图，已经指定的正式美术永远不会被覆盖。
            {
                renderer.sprite = sprite; // 填入传入的精灵图。
            }

            renderer.sortingOrder = sortingOrder; // 设置渲染层级，保证底图在下、支管居中、接头在上。
            return child; // 返回子物体。
        }

        private void UpdateOpeningsVisual() // 根据当前基础形状显隐对应支管。
        {
            if (armUp == null) // 如果支管尚未初始化。
            {
                return; // 直接返回，避免空引用。
            }

            armUp.SetActive(false); // 默认隐藏上支管。
            armDown.SetActive(false); // 默认隐藏下支管。
            armLeft.SetActive(false); // 默认隐藏左支管。
            armRight.SetActive(false); // 默认隐藏右支管。
            centerHub.SetActive(true); // 中心接头始终保持显示。

            PipeDirection[] openings = PipeShapeUtility.GetBaseOpenings(pipeShape); // 取得当前形状在零度时的所有出口。

            for (int i = 0; i < openings.Length; i++) // 遍历所有出口方向。
            {
                switch (openings[i]) // 根据出口方向激活对应支管。
                {
                    case PipeDirection.Up: // 上方出口。
                        armUp.SetActive(true); // 激活上支管。
                        break; // 结束分支。
                    case PipeDirection.Down: // 下方出口。
                        armDown.SetActive(true); // 激活下支管。
                        break; // 结束分支。
                    case PipeDirection.Left: // 左方出口。
                        armLeft.SetActive(true); // 激活左支管。
                        break; // 结束分支。
                    case PipeDirection.Right: // 右方出口。
                        armRight.SetActive(true); // 激活右支管。
                        break; // 结束分支。
                }
            }
        }

        private void ApplyColorToVisuals(Color color) // 将指定颜色赋值给中心接头与所有支管。
        {
            ApplyColorToVisual(centerHub, color); // 给中心接头染色。
            ApplyColorToVisual(armUp, color); // 给上支管染色。
            ApplyColorToVisual(armDown, color); // 给下支管染色。
            ApplyColorToVisual(armLeft, color); // 给左支管染色。
            ApplyColorToVisual(armRight, color); // 给右支管染色。
        }

        private void ApplyColorToVisual(GameObject obj, Color color) // 为单个物体的渲染器设置颜色。
        {
            if (obj == null) // 检查物体是否存在。
            {
                return; // 为空则直接返回。
            }

            SpriteRenderer spriteRenderer = obj.GetComponent<SpriteRenderer>(); // 优先取精灵渲染器。

            if (spriteRenderer != null) // 如果是 Sprite 显示。
            {
                spriteRenderer.color = color; // 直接改颜色，不新建材质，避免破坏合批。
                return; // 结束处理。
            }

            Renderer renderer = obj.GetComponent<Renderer>(); // 兜底：兼容旧的网格渲染器。

            if (renderer != null) // 如果仍有渲染器。
            {
                renderer.material.color = color; // 更新材质主颜色。
            }
        }

        private int NormalizeRotationSteps(int steps) // 把任意整数方向转换为零到三之间的合法旋转次数。
        {
            int normalized = steps % 4; // 先按四个方向取余数。
            return normalized < 0 ? normalized + 4 : normalized; // 处理负数，确保结果仍是零到三。
        }
    }
}
