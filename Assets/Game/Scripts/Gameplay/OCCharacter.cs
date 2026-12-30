using System; // 引入基础系统命名空间，支持 Action 回调委托。
using System.Collections; // 引入集合命名空间，支持 IEnumerator 协程运行。
using UnityEngine; // 引入 Unity 核心命名空间，支持 MonoBehaviour、Vector3、Transform 和色彩设置。

namespace CasualGame // 使用项目命名空间，保持与项目整体架构一致。
{
    public sealed class OCCharacter : MonoBehaviour // 定义代表玩家角色 OC 的组件，负责外观显示、待机与移动动画。
    {
        [SerializeField] private float moveSpeed = 4f; // 角色在管道中通行的移动速度。
        [SerializeField] private float hopHeight = 0.3f; // 角色行走时单步弹跳跳跃的最大高度。
        [SerializeField] private float idleFloatSpeed = 3f; // 角色待机呼吸浮动的频率速度。
        [SerializeField] private float idleFloatRange = 0.08f; // 角色待机呼吸浮动的上下位移幅度。

        private Vector3 basePosition; // 记录角色当前站位的基准中心坐标。
        private Coroutine walkCoroutine; // 保存当前正在执行的行走协程引用，方便被打断或重置。
        private Coroutine celebrateCoroutine; // 保存当前正在执行的庆祝协程引用。
        private bool isMoving; // 标记角色当前是否正处于移动状态。
        private GameObject visualRoot; // 保存角色视觉外观根节点对象。

        public bool IsMoving => isMoving; // 对外提供角色当前是否正在移动的状态。

        private void Awake() // 组件生命周期唤醒方法，初始化视觉外观。
        {
            EnsureVisuals(); // 检查并创建角色外观。
            basePosition = transform.position; // 记录初始摆放坐标作为待机浮动基准点。
        }

        private void Update() // Unity 每一帧刷新，播放待机呼吸浮动。
        {
            if (!isMoving && celebrateCoroutine == null) // 仅在既没有移动也没有庆祝时播放待机浮动。
            {
                float yOffset = Mathf.Sin(Time.time * idleFloatSpeed) * idleFloatRange; // 使用正弦波计算周期性平滑浮动位移。
                transform.position = basePosition + new Vector3(0f, yOffset, 0f); // 将上下浮动偏移叠加到基准坐标。
            }
        }

        public void SetBasePosition(Vector3 newPosition) // 设置角色的基准站位坐标。
        {
            basePosition = newPosition; // 更新记录的基准位置。
            transform.position = newPosition; // 立即同步场景中的世界坐标。
        }

        public void WalkToHome(Vector3[] waypoints, Action onArrived = null) // 命令角色沿着指定的管道路径点移动至终点。
        {
            if (waypoints == null || waypoints.Length == 0) // 校验传入路径点数组的有效性。
            {
                onArrived?.Invoke(); // 无有效路径时直接回调到达。
                return; // 结束执行。
            }

            if (walkCoroutine != null) // 如果已有正在进行的行走协程。
            {
                StopCoroutine(walkCoroutine); // 停止旧协程以防冲突。
            }

            walkCoroutine = StartCoroutine(WalkRoutine(waypoints, onArrived)); // 启动行走协程并保存其引用。
        }

        public void Celebrate() // 命令角色播放通关庆祝跳跃动画。
        {
            if (celebrateCoroutine != null) // 如果已有庆祝协程正在运行。
            {
                StopCoroutine(celebrateCoroutine); // 停止旧协程。
            }

            celebrateCoroutine = StartCoroutine(CelebrateRoutine()); // 启动通关庆祝协程。
        }

        public void ResetCharacter(Vector3 startPosition) // 重置角色状态与位置。
        {
            if (walkCoroutine != null) // 如果正在行走中。
            {
                StopCoroutine(walkCoroutine); // 停止行走协程。
                walkCoroutine = null; // 清空引用。
            }

            if (celebrateCoroutine != null) // 如果正在庆祝中。
            {
                StopCoroutine(celebrateCoroutine); // 停止庆祝协程。
                celebrateCoroutine = null; // 清空引用。
            }

            isMoving = false; // 重置移动标记。
            transform.localScale = Vector3.one; // 恢复模型默认缩放大小。
            transform.localRotation = Quaternion.identity; // 恢复模型默认朝向角度。
            SetBasePosition(startPosition); // 恢复初始基准站位。
        }

        private IEnumerator WalkRoutine(Vector3[] waypoints, Action onArrived) // 角色沿路径移动的核心协程。
        {
            isMoving = true; // 标记开始移动。

            for (int i = 0; i < waypoints.Length; i++) // 依次遍历每个路径点。
            {
                Vector3 startPos = transform.position; // 记录当前线段的起点位置。
                Vector3 targetPos = waypoints[i]; // 获取当前目标路径点的位置。
                targetPos.z = transform.position.z; // 保持 Z 轴深度与场景对齐。
                float distance = Vector3.Distance(startPos, targetPos); // 计算起点与目标点之间的直线距离。
                float duration = Mathf.Max(0.05f, distance / moveSpeed); // 计算通过该段路径需要消耗的时间。
                float elapsed = 0f; // 记录当前路段已消耗的时间。

                while (elapsed < duration) // 在持续时间内逐帧插值移动。
                {
                    elapsed += Time.deltaTime; // 累加当前帧耗时。
                    float progress = Mathf.Clamp01(elapsed / duration); // 计算当前路段的完成进度百分比。
                    Vector3 linearPos = Vector3.Lerp(startPos, targetPos, progress); // 计算线性插值坐标。
                    float hopOffset = Mathf.Sin(progress * Mathf.PI) * hopHeight; // 使用半周期正弦波营造单步跳跃弧线。
                    transform.position = linearPos + new Vector3(0f, hopOffset, 0f); // 将跳跃位移附加到移动坐标上。
                    yield return null; // 挂起并等待下一帧继续。
                }

                transform.position = targetPos; // 确保精准停靠在目标路径点上。
                basePosition = targetPos; // 同步当前停靠点为基准站位。
            }

            isMoving = false; // 标记移动完成。
            walkCoroutine = null; // 清空协程引用。
            onArrived?.Invoke(); // 触发到达终点的回调事件。
        }

        private IEnumerator CelebrateRoutine() // 庆祝通关的欢快跳跃旋转协程。
        {
            Vector3 startBase = basePosition; // 记录庆祝前的基准站位。

            for (int loop = 0; loop < 3; loop++) // 连续进行三次胜利小跳跃。
            {
                float duration = 0.4f; // 单次跳跃持续时间。
                float elapsed = 0f; // 已消耗时间计时。

                while (elapsed < duration) // 在单次跳跃周期内平滑更新。
                {
                    elapsed += Time.deltaTime; // 累加帧耗时。
                    float t = elapsed / duration; // 计算时间比例。
                    float jumpY = Mathf.Sin(t * Mathf.PI) * 0.6f; // 计算跳跃曲线高度。
                    transform.position = startBase + new Vector3(0f, jumpY, 0f); // 应用跳跃高度。
                    transform.localRotation = Quaternion.Euler(0f, 0f, t * 360f); // 配合跳跃执行一整圈顺畅空翻。
                    yield return null; // 挂起并等待下一帧。
                }
            }

            transform.position = startBase; // 庆祝结束后精准归位。
            transform.localRotation = Quaternion.identity; // 角度精准回正。
            celebrateCoroutine = null; // 清空庆祝协程引用。
        }

        private void EnsureVisuals() // 确保角色的视觉外观已构建。
        {
            if (visualRoot != null) // 如果视觉根节点已经存在。
            {
                return; // 直接返回现有模型。
            }

            Transform existing = transform.Find("Visual"); // 尝试寻找名为 Visual 的子物体。

            if (existing != null) // 如果已有该子物体（例如来自正式角色预制体）。
            {
                visualRoot = existing.gameObject; // 直接复用，里面的正式美术一个字节都不动。
                return; // 结束构建。
            }

            visualRoot = new GameObject("Visual"); // 创建视觉表现根节点。
            visualRoot.transform.SetParent(transform, false); // 将其设置为角色的子对象。

            GameObject body = CreateSpritePart("Body", new Vector3(0f, 0.35f, -0.2f), new Vector3(0.6f, 0.7f, 1f)); // 创建圆形身体，位置略微前移避免被管道遮挡。
            SetSpriteColor(body, new Color(1f, 0.85f, 0.2f)); // 为身躯涂上亮丽的明黄色。

            GameObject face = CreateSpritePart("FaceEyes", new Vector3(0f, 0.45f, -0.3f), new Vector3(0.28f, 0.08f, 1f)); // 创建面部眼睛装饰条。
            SetSpriteColor(face, new Color(0.2f, 0.15f, 0.1f)); // 设置可爱的深棕色。

            GameObject hat = CreateSpritePart("Hat", new Vector3(0f, 0.78f, -0.25f), new Vector3(0.32f, 0.14f, 1f)); // 创建头顶的小帽子。
            SetSpriteColor(hat, new Color(0.95f, 0.3f, 0.4f)); // 涂上可爱的玫粉色。
        }

        private GameObject CreateSpritePart(string partName, Vector3 localPos, Vector3 localScale) // 创建一个挂有占位精灵图的视觉部件。
        {
            GameObject part = new GameObject(partName); // 创建部件对象。
            part.transform.SetParent(visualRoot.transform, false); // 挂载到视觉根节点下。
            part.transform.localPosition = localPos; // 设置本地坐标。
            part.transform.localScale = localScale; // 设置显示尺寸。
            SpriteRenderer renderer = part.AddComponent<SpriteRenderer>(); // 添加精灵渲染器。
            renderer.sprite = PlaceholderSpriteFactory.Circle; // 使用圆形占位图。
            renderer.sortingOrder = 5; // 角色始终画在管道的上层。
            return part; // 返回创建好的部件。
        }

        private static void SetSpriteColor(GameObject obj, Color color) // 给部件的精灵渲染器染色。
        {
            SpriteRenderer renderer = obj.GetComponent<SpriteRenderer>(); // 取得精灵渲染器。

            if (renderer != null) // 如果渲染器存在。
            {
                renderer.color = color; // 更新显示颜色。
            }
        }
    }
}
