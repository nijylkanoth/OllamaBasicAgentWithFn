
////https://github.com/laurentkempe/aiPlayground/blob/main/SKOllamaAgentWithFunction/Program.cs

var builder = Kernel.CreateBuilder();
builder.AddOllamaChatCompletion("llama3.2:3b", new HttpClient() { BaseAddress = new Uri("http://localhost:11434"), Timeout = TimeSpan.FromMinutes(7) });


var kernel = builder.Build();

while (true)
{
    Console.WriteLine("Enter the city name, for which you would like to know the current time");
    var query = Console.ReadLine();
    if (query?.ToLower() == "exit") break;

    var result = await GetUserQueryResponseAsync(query);
    Console.WriteLine(result);

}


async Task<ChatHistory> GetLLMResponse(ChatCompletionAgent agent, ChatHistory chatMessage)
{
    ChatHistory chatResponse= [];

    await foreach (var response in agent.InvokeAsync(chatMessage))
    {
        chatResponse.Add(response);

        //Console.WriteLine($"{response.Message}");
    }

    return chatResponse;
}

ChatCompletionAgent AgentBuilder(string instructions)
{
    return new ChatCompletionAgent()
    {
        Instructions = instructions,
        Name = "My Chat Agent",
        Kernel = kernel,
        Arguments = new KernelArguments(new PromptExecutionSettings() { FunctionChoiceBehavior = FunctionChoiceBehavior.Auto() })
    };

}

ChatHistory UserContentBuilder(string userContent)
{
    return [new ChatMessageContent(AuthorRole.User, userContent)];

}

async Task<string?> GetCountryNameAsync(string city)
{
    string instructions = """
            You are a helpful assistant that can answer questions related to locations.
            Use the city name to strictly return the country name of the city 
            """;

    var response = await GetLLMResponse(AgentBuilder(instructions), UserContentBuilder($"What is the country name of the city - {city}"));

    return response?.Last()?.Content;
}


async Task<string?> GetDateTimeFormatAsync(string city)
{
    string instructions = """
            You are a helpful assistant that provides C# Full DateTime format string only. When asked for a city's datetime format, be specific and provide only the appropriate full date/time format strings that can be used with DateTime.ToString() in C# as your response. Do not be verbose and do not hallucinate.
            """;

    var response = await GetLLMResponse(AgentBuilder(instructions), UserContentBuilder($"What is the full date/time pattern of the city - {city}"));

    return response?.Last()?.Content;
}

async Task<string?> GetCityDetailsUsingPluginAsync(string? country,string? city, string? datetimeFormat)
{
    string instructions = """
            You are a helpful assistant about different locations. Do not be verbose and do not hallucinate.
            """;

    var plugin = KernelPluginFactory.CreateFromFunctions("DateTime", "Get the current time for a city", [KernelFunctionFactory.CreateFromMethod(GetCurrentTime)]);

    ChatCompletionAgent agent = AgentBuilder(instructions);
    agent.Kernel.Plugins.Add(plugin);

    var response = await GetLLMResponse(agent, UserContentBuilder($"What time is it in, {country}, {city} using datetimeformat {datetimeFormat}"));
    agent.Kernel.Plugins.Clear();

    return response?.Last()?.Content;
}

async Task<string?> GetUserQueryResponseAsync(string city)
{

    Task<string?> countryNameTask = GetCountryNameAsync(city);
    Task<string?> datetimeFormatTask = GetDateTimeFormatAsync(city);
    string? result=string.Empty;

    try {

        await Task.WhenAll(countryNameTask, datetimeFormatTask);

        string? countryName = countryNameTask.Result;
        string? datetimeFormat = datetimeFormatTask.Result;

        result = await GetCityDetailsUsingPluginAsync(countryName, city, datetimeFormat);

    }
    catch(Exception ex)
    {

    }

    return result;
}


[KernelFunction, Description("Get the current time for a city")]
string GetCurrentTime(string country, string city, string datetimeFormat) => $"The current time in {country},{city} is {DateTime.Now.ToString(datetimeFormat)}. ";




