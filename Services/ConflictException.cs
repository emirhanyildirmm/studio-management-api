namespace StudioManagement.Services;

// İstek biçim olarak doğru ama mevcut kayıtlar buna izin vermiyor: örneğin oturumu olan salonu silmek.
// ApiExceptionFilter bu hatayı 409 Conflict yanıtına çevirir.
public class ConflictException(string message) : Exception(message);
