using System;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using RevueCraftersExam.Models;


namespace RestSharpTests;

[TestFixture]
public class Tests
{
    private RestClient _client;
    private const string BaseUrl = "http://144.91.123.158:91/";
    private static string lastCreatedRevueId;
    private const string staticToken = "";
    private const string loginEmail = "ani09876@example.com";
    private const string loginPass = "123456789";

    [OneTimeSetUp]
    public void SetUp()
    {
        string jwtToken;
        if (!string.IsNullOrEmpty(staticToken))
        {
            jwtToken = staticToken;
        }
        else
        {
            jwtToken = GetJwtToken(loginEmail, loginPass);
        }

        var options = new RestClientOptions(BaseUrl)
        {
            Authenticator = new JwtAuthenticator(jwtToken)
        };
        _client = new RestClient(options); // Initialize the RestClient with the base URL and JWT token
    }

    private string GetJwtToken(string email, string password)
    {
        var tempClient = new RestClient(BaseUrl);
        var request = new RestRequest("api/User/Authentication", Method.Post);
        request.AddJsonBody(new { email, password });

        var response = tempClient.Execute(request);
        if (response.StatusCode == HttpStatusCode.OK)
        {
            var content = JsonSerializer.Deserialize<JsonElement>(response.Content);
            var token = content.GetProperty("accessToken").GetString();

            if (!string.IsNullOrWhiteSpace(token))
            {
                return token;
            }
            else
            {
                throw new InvalidOperationException("JWT token is null or empty.");
            }
        }
        else
        {
            throw new InvalidOperationException($"Failed to get JWT token. Status code: {response.StatusCode}");
        }
    }

    // Tests
    [Order(1)]
    [Test]
    public void CreateNewRevueWithRequiredFieldsTest()
    {
        // Create a test to send a POST request to add a new revue.

        var revueFields = new RevueDTO
        {
            Title = "Test Revue",
            Url = "https://js(M*dE5#-vdBo{^\\z7PD3y+ZD[9\\~LHe~XF,8VZi~z*mYkAu^*fT4w(\"?!5kZ3.bmp",
            Description = "This is a test revue."

        };

        var request = new RestRequest("api/Revue/Create", Method.Post);
        request.AddJsonBody(revueFields);
        var response = _client.Execute(request);

        // Assert that the response status code is OK (200)
        Assert.That(response.StatusCode == HttpStatusCode.OK, $"Expected status code 200, but got {response.StatusCode}");

        // Assert that the response message indicates the revue was "Successfully created!"
        var responseContent = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
        Assert.That(responseContent.Msg == "Successfully created!", $"Expected message 'Successfully created!', but got {responseContent.Msg}");
    }

    [Order(2)]
    [Test]
    public void GetAllRevuesTest()
    {
        // Create a test to send a GET request to list all revues.
        var request = new RestRequest("api/Revue/All", Method.Get);
        var response = _client.Execute(request);

        // Assert that the response status code is OK (200)
        Assert.That(response.StatusCode == HttpStatusCode.OK, $"Expected status code 200, but got {response.StatusCode}");

        // Assert that the response contains a non-empty array.
        var responseContent = JsonSerializer.Deserialize<List<ApiResponseDTO>>(response.Content);
        Assert.That(responseContent.Count > 0, "Expected a non-empty array of revues.");

        // Store the id of the last created revue in a static member of the test class to maintain its value between test runs.
        lastCreatedRevueId = responseContent.Last().RevueId;

    }

    [Order(3)]
    [Test]
    public void EditLastCreatedRevueTest()
    {
        // Create a test that sends a PUT request to edit the revue.

        var updatedRevueFields = new RevueDTO
        {
            Title = "Updated Test Revue",
            Url = "",
            Description = "This is an updated test revue."
        };

        var request = new RestRequest($"api/Revue/Edit/", Method.Put);
        request.AddQueryParameter("revueId", lastCreatedRevueId);
        request.AddJsonBody(updatedRevueFields);
        var response = _client.Execute(request);

        // Use the id that you stored in the previous request, as a query parameter.
        // Assert that the response status code is OK (200)
        Assert.That(response.StatusCode == HttpStatusCode.OK, $"Expected status code 200, but got {response.StatusCode}");

        // Assert that the response message indicates the revue was "Edited successfully"
        var responseContent = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
        Assert.That(responseContent.Msg == "Edited successfully", $"Expected message 'Edited successfully', but got {responseContent.Msg}");

    }

    [Order(4)]
    [Test]
    public void DeleteLastEditedRevue()
    {
        // Create a test that sends a DELETE request.
        // Use the id that you stored in the "Get All Revues" request as a query parameter.
        var request = new RestRequest($"api/Revue/Delete", Method.Delete);
        request.AddQueryParameter("revueId", lastCreatedRevueId);
        var response = _client.Execute(request);


        // Assert that the response status code is OK (200)
        Assert.That(response.StatusCode == HttpStatusCode.OK, $"Expected status code 200, but got {response.StatusCode}");

        // Confirm that the response message is "The revue is deleted!" 
        var responseContent = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
        Assert.That(responseContent.Msg == "The revue is deleted!", $"Expected message 'The revue is deleted!', but got {responseContent.Msg}");

    }

    [Order(5)]
    [Test]
    public void CreateRevueWithoutRequiredFieldsTest()
    {
        // Write a test that attempts to create a revue with missing required fields (Title, Description).
        var revueFields = new RevueDTO
        {
            Title = "",
            Url = "",
            Description = ""

        };

        var request = new RestRequest("api/Revue/Create", Method.Post);
        request.AddJsonBody(revueFields);
        var response = _client.Execute(request);

        // Assert that the response status code is BadRequest (400)
        Assert.That(response.StatusCode == HttpStatusCode.BadRequest, $"Expected status code 400, but got {response.StatusCode}");
    }

    [Order(6)]
    [Test]
    public void EditNonExistingRevueTest()
    {
        // Write a test to send a PUT request to edit a revue with a RevueId that does not exist.
        var updatedRevueFields = new RevueDTO
        {
            Title = "Updated Test Revue",
            Url = "",
            Description = "This is an updated test revue."
        };
        var request = new RestRequest($"api/Revue/Edit/", Method.Put);
        var notExistingId = "123";
        request.AddQueryParameter("revueId", notExistingId);
        request.AddJsonBody(updatedRevueFields);
        var response = _client.Execute(request);

        // Assert that the response status code is BadRequest (400).
        Assert.That(response.StatusCode == HttpStatusCode.BadRequest, $"Expected status code 400, but got {response.StatusCode}");

        // Assert that the response message indicates "There is no such revue!"
        var responseContent = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
        Assert.That(responseContent.Msg == "There is no such revue!", $"Expected message 'There is no such revue!', but got {responseContent.Msg}");

    }

    [Order(7)]
    [Test]
    public void DeleteNonExistingRevueTest()
    {
        // Write a test to send a DELETE request to edit a revue with a RevueId that does not exist.
        var request = new RestRequest($"api/Revue/Delete", Method.Delete);
        var notExistingId = "123";
        request.AddQueryParameter("revueId", notExistingId);
        var response = _client.Execute(request);

        // Assert that the response status code is BadRequest (400)
        Assert.That(response.StatusCode == HttpStatusCode.BadRequest, $"Expected status code 400, but got {response.StatusCode}");

        // Assert that the response message indicates "There is no such revue!"
        var responseContent = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
        Assert.That(responseContent.Msg == "There is no such revue!", $"Expected message 'There is no such revue!', but got {responseContent.Msg}");

    }

    [OneTimeTearDown]
    public void TearDown()
    {
        _client?.Dispose();
    }

}