
using ImplementaionServices.ToolsCallingService;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using Models.DTOs;

namespace WebAppAPIDemo.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WeatherController : ControllerBase
    {
        private readonly IChatClient funClient;

        public WeatherController(IChatClient funClient)
        {
            this.funClient = funClient;
        }
        [HttpPost("chat")]
        public async Task<IActionResult> ChatWithFunctionAsync([FromBody] DTOinput question)
        {
            if (question == null || string.IsNullOrWhiteSpace(question.InputText))
            {
                return BadRequest("问题内容不能为空。");
            }

            try
            {
                var conversation = new List<ChatMessage>
                {
                    new ChatMessage(ChatRole.System, "你是一个非常优秀的人工智能助手，可以调用一些本地函数进行加强处理。"),
                    new ChatMessage(ChatRole.User, question.InputText)
                };

                var chatOptions = new ChatOptions()
                {
                    Tools = [AIFunctionFactory.Create(new GetWeatherAsync().GetWeather)]
                };

                var response = await funClient.GetResponseAsync(conversation, chatOptions);

                var responseMessage = response.Messages?.LastOrDefault();
                string assistantReply = "AI模型未能生成有效回复。";

                if (responseMessage != null && !string.IsNullOrEmpty(responseMessage.Text))
                {
                    assistantReply = responseMessage.Text + "\n Tokens使用情况如下：\n" + $"输入Tokens = {response.Usage?.InputTokenCount ?? 0}\n 输出Tokens = {response.Usage?.OutputTokenCount ?? 0} \n 总Tokens = {response.Usage?.TotalTokenCount ?? 0}";
                    conversation.Add(new ChatMessage(ChatRole.Assistant, assistantReply));
                }

                return Ok(assistantReply);
            }
            catch (Exception ex)
            {
                return BadRequest($"服务器内部错误: {ex.Message}");
            }
        }


    }
}
