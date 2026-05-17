namespace Duocare.Services;

using Duocare.Models;
using Microsoft.Maui.Storage;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;

public class ApiServices
{
    private static readonly HttpClient _httpClient = new HttpClient
    {
        BaseAddress = new Uri("http://localhost:5032/")


    };

    // ============================================================
    // GESTOR DE ERRORES INTELIGENTE
    // ============================================================
    private async Task HandleResponseError(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();

        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            bool isLoginAttempt =
                response.RequestMessage?.RequestUri?.ToString()
                    .Contains("login", StringComparison.OrdinalIgnoreCase) == true;

            if (isLoginAttempt)
                throw new Exception(!string.IsNullOrWhiteSpace(body) ? body : "Correo o contraseña incorrectos.");
            else
                throw new Exception("Tu sesión ha caducado. Por favor, usa el menú para 'Cerrar sesión' y vuelve a entrar.");
        }

        throw new Exception($"Error {(int)response.StatusCode}: {body}");
    }

    // ============================================================
    // Helpers JWT
    // ============================================================
    public void SetBearerToken(string? token)
    {
        _httpClient.DefaultRequestHeaders.Authorization =
            string.IsNullOrWhiteSpace(token)
                ? null
                : new AuthenticationHeaderValue("Bearer", token);
    }

    private void EnsureBearerFromPreferences()
    {
        var token = Preferences.Get("AuthToken", "");

        if (string.IsNullOrWhiteSpace(token))
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;
            return;
        }

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    public void ClearSession()
    {
        Preferences.Remove("AuthToken");
        Preferences.Remove("CurrentUserId");
        Preferences.Remove("CurrentUserEmail");
        Preferences.Remove("CurrentUserPhotoPath");
        Preferences.Remove("UserName");
        Preferences.Set("ProfileCompleted", false);
        SetBearerToken(null);
    }

    // ============================================================
    // AUTH
    // ============================================================
    public async Task RegisterAsync(RegisterRequest dto)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/register", dto);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest dto)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/login", dto);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        var options = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        var data = await response.Content.ReadFromJsonAsync<LoginResponse>(options)
                   ?? throw new Exception("Respuesta de login vacía.");

        Preferences.Set("AuthToken", data.Token);
        Preferences.Set("CurrentUserId", data.UserId);
        Preferences.Set("CurrentUserEmail", data.Email);

        if (!string.IsNullOrWhiteSpace(data.FullName))
            Preferences.Set("UserName", data.FullName);

        SetBearerToken(data.Token);

        return data;
    }

    public async Task ForgotPasswordAsync(string email)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/forgot-password", new { Email = email });
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);
    }

    public async Task ResetPasswordAsync(string userId, string token, string newPassword)
    {
        var dto = new
        {
            UserId = userId,
            Token = token,
            NewPassword = newPassword
        };

        var response = await _httpClient.PostAsJsonAsync("api/auth/reset-password", dto);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);
    }

    public async Task LogoutAsync()
    {
        EnsureBearerFromPreferences();
        try { _ = await _httpClient.PostAsync("api/auth/logout", content: null); } catch { }
        ClearSession();
    }

    // ============================================================
    // AUTH - Change*
    // ============================================================
    public async Task<string> ChangeNameAsync(string newName)
    {
        EnsureBearerFromPreferences();

        var res = await _httpClient.PostAsJsonAsync("api/auth/change-name",
            new ChangeNameRequest(newName));

        if (!res.IsSuccessStatusCode) await HandleResponseError(res);

        var json = await res.Content.ReadFromJsonAsync<ChangeNameResponse>();
        return json?.FullName ?? newName;
    }

    public async Task ChangePasswordAsync(string currentPassword, string newPassword)
    {
        EnsureBearerFromPreferences();

        var res = await _httpClient.PostAsJsonAsync("api/auth/change-password",
            new ChangePasswordRequest(currentPassword, newPassword));

        if (!res.IsSuccessStatusCode) await HandleResponseError(res);
    }

    public async Task ChangePhotoAsync(string base64Image)
    {
        EnsureBearerFromPreferences();

        var res = await _httpClient.PostAsJsonAsync("api/auth/change-photo",
            new ChangePhotoRequest(base64Image));

        if (!res.IsSuccessStatusCode) await HandleResponseError(res);
    }

    // ============================================================
    // USERS
    // ============================================================
    public async Task<UserListDto> FindUserByEmailAsync(string email)
    {
        EnsureBearerFromPreferences();

        var url = $"api/users/find?email={Uri.EscapeDataString(email)}";
        var response = await _httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<UserListDto>()
               ?? throw new Exception("Respuesta vacía al buscar usuario.");
    }

    // ============================================================
    // RECORDS
    // ============================================================
    public async Task<RecordResponse> CreateRecordAsync(RecordCreateRequest dto)
    {
        EnsureBearerFromPreferences();

        var response = await _httpClient.PostAsJsonAsync("api/records", dto);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<RecordResponse>()
               ?? throw new Exception("Respuesta vacía al crear registro.");
    }

    public async Task<RecordResponse> UpdateRecordAsync(int id, RecordCreateRequest dto)
    {
        EnsureBearerFromPreferences();

        var response = await _httpClient.PutAsJsonAsync($"api/records/{id}", dto);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<RecordResponse>()
               ?? throw new Exception("Respuesta vacía al actualizar registro.");
    }

    public async Task<RecordResponse?> GetMyRecordAsync()
    {
        EnsureBearerFromPreferences();

        var response = await _httpClient.GetAsync("api/records/me");
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<RecordResponse?>();
    }

    public async Task<List<RecordResponse>> GetMyRecordsAsync()
    {
        EnsureBearerFromPreferences();

        var response = await _httpClient.GetAsync("api/records/me/all");
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<List<RecordResponse>>()
               ?? new List<RecordResponse>();
    }

    public async Task<RecordResponse?> GetRecordsByUserIdAsync(string userId)
    {
        EnsureBearerFromPreferences();

        var response = await _httpClient.GetAsync($"api/records/user/{Uri.EscapeDataString(userId)}");
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<RecordResponse?>();
    }

    // ============================================================
    // APPOINTMENTS
    // ============================================================
    public async Task<AppointmentResponse> CreateAppointmentAsync(AppointmentCreateRequest dto)
    {
        EnsureBearerFromPreferences();

        var response = await _httpClient.PostAsJsonAsync("api/appointments", dto);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<AppointmentResponse>()
               ?? throw new Exception("Respuesta vacía al crear cita.");
    }

    // NUEVO: Crear pareja (Entrega + Devolución borrador +7 días)
    public async Task<AppointmentPairResponse> CreateAppointmentPairAsync(AppointmentPairCreateRequest dto)
    {
        EnsureBearerFromPreferences();

        var response = await _httpClient.PostAsJsonAsync("api/appointments/pair", dto);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<AppointmentPairResponse>()
               ?? throw new Exception("Respuesta vacía al crear pareja de citas.");
    }

    // NUEVO: Obtener cita por ID (precargar devolución borrador)
    public async Task<AppointmentResponse> GetAppointmentByIdAsync(int id)
    {
        EnsureBearerFromPreferences();

        var response = await _httpClient.GetAsync($"api/appointments/{id}");
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<AppointmentResponse>()
               ?? throw new Exception("Respuesta vacía al obtener cita.");
    }

    // NUEVO: Actualizar cita (guardar hora/lugar de devolución)
    public async Task<AppointmentResponse> UpdateAppointmentAsync(int id, AppointmentUpdateRequest dto)
    {
        EnsureBearerFromPreferences();

        var response = await _httpClient.PutAsJsonAsync($"api/appointments/{id}", dto);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<AppointmentResponse>()
               ?? throw new Exception("Respuesta vacía al actualizar cita.");
    }

    public async Task<AppointmentsPagedResponse> GetMyAppointmentsAsync(int page = 1, int pageSize = 10)
    {
        EnsureBearerFromPreferences();

        // IMPORTANTE: aquí es & y no &amp;
        var response = await _httpClient.GetAsync($"api/appointments/me?page={page}&pageSize={pageSize}");
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<AppointmentsPagedResponse>()
               ?? new AppointmentsPagedResponse();
    }

    public async Task<AppointmentResponse?> AcceptAppointmentAsync(int id)
    {
        EnsureBearerFromPreferences();

        using var content = new StringContent("");
        var response = await _httpClient.PutAsync($"api/appointments/{id}/accept", content);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<AppointmentResponse?>();
    }

    public async Task<AppointmentResponse?> RejectAppointmentAsync(int id)
    {
        EnsureBearerFromPreferences();

        using var content = new StringContent("");
        var response = await _httpClient.PutAsync($"api/appointments/{id}/reject", content);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<AppointmentResponse?>();
    }

    public async Task<AppointmentResponse?> CompleteAppointmentAsync(int id)
    {
        EnsureBearerFromPreferences();

        using var content = new StringContent("");
        var response = await _httpClient.PutAsync($"api/appointments/{id}/complete", content);
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);

        return await response.Content.ReadFromJsonAsync<AppointmentResponse?>();
    }

    // ELIMINAR CITA
    public async Task DeleteAppointmentAsync(int id)
    {
        EnsureBearerFromPreferences();

        var response = await _httpClient.DeleteAsync($"api/appointments/{id}");
        if (!response.IsSuccessStatusCode) await HandleResponseError(response);
    }

    // ============================================================
    // EMAIL (MAILTRAP)
    // ============================================================
    public async Task SendAppointmentEmailAsync(string toEmail, AppointmentResponse appt)
    {
        EnsureBearerFromPreferences();

        var subject = appt.Kind?.Equals("Devolucion", StringComparison.OrdinalIgnoreCase) == true
            ? "Cita de devolución programada"
            : "Cita de entrega/recogida programada";

        var payload = new
        {
            To = toEmail,
            Subject = subject,
            Message =
                $"Tienes una nueva cita:\n\n" +
                $"📌 Tipo: {appt.Kind}\n" +
                $"📅 Fecha: {appt.Date:dd/MM/yyyy HH:mm}\n" +
                $"📍 Dirección: {appt.Address}\n" +
                $"👤 Receptor: {appt.ReceiverEmail}\n\n" +
                $"Este correo fue enviado automáticamente desde DuoCare."
        };

        var response = await _httpClient.PostAsJsonAsync("api/email/send", payload);

        if (!response.IsSuccessStatusCode)
            await HandleResponseError(response);
    }

    // ============================================================
    // DETECCIÓN DE MASCOTAS Y NIÑOS
    // ============================================================
    public async Task<bool> HasPetsAsync()
    {
        EnsureBearerFromPreferences();

        var res = await _httpClient.GetAsync("api/pets/me");
        if (!res.IsSuccessStatusCode) return false;

        var list = await res.Content.ReadFromJsonAsync<List<PetModel>>();
        return list != null && list.Count > 0;
    }

    public async Task<bool> HasChildrenAsync()
    {
        EnsureBearerFromPreferences();

        var res = await _httpClient.GetAsync("api/children/me");
        if (!res.IsSuccessStatusCode) return false;

        var list = await res.Content.ReadFromJsonAsync<List<ChildModel>>();
        return list != null && list.Count > 0;
    }
}

// ============================================================
// DTOs FRONTEND
// ============================================================

public record RegisterRequest(string Email, string FullName, string Password, string ConfirmPassword);
public record LoginRequest(string Email, string Password);

public class LoginResponse
{
    public string Token { get; set; } = "";
    public string UserId { get; set; } = "";
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string ProfilePhotoBase64 { get; set; } = "";
    public DateTime Expires { get; set; }
}

public class UserListDto
{
    public string Id { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
}

public record RecordCreateRequest(string Name, string Type, string Medication, string MedicalData, string Notes, string ExtraDataJson);

public class RecordResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Medication { get; set; } = "";
    public string MedicalData { get; set; } = "";
    public string Notes { get; set; } = "";
    public string UserId { get; set; } = "";
    public string ExtraDataJson { get; set; } = "";
}

public record ChangeNameRequest(string NewName);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record ChangePhotoRequest(string Base64Image);

public class ChangeNameResponse
{
    public string FullName { get; set; } = "";
}

// Cita normal
public record AppointmentCreateRequest(
    string ReceiverId,
    DateTime Date,
    double Latitude,
    double Longitude,
    string Address,
    string? Kind = null
);

//  NUEVO: crear pareja (Entrega + Devolución borrador)
public record AppointmentPairCreateRequest(
    string ReceiverId,
    DateTime Date,
    double Latitude,
    double Longitude,
    string Address,
    int ReturnAfterDays = 7
);

// NUEVO: actualizar cita (configurar devolución)
public record AppointmentUpdateRequest(
    DateTime Date,
    double Latitude,
    double Longitude,
    string Address
);

public class AppointmentResponse
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string SenderId { get; set; } = "";
    public string ReceiverId { get; set; } = "";
    public string ReceiverEmail { get; set; } = "";
    public string Address { get; set; } = "";

    // NUEVO
    public string Kind { get; set; } = "Entrega";
    public string SeriesId { get; set; } = "";
    public bool IsDraft { get; set; }
}

public class AppointmentPairResponse
{
    public AppointmentResponse First { get; set; } = new();
    public AppointmentResponse Return { get; set; } = new();
}

public class AppointmentsPagedResponse
{
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public List<AppointmentResponse> Data { get; set; } = new();
}