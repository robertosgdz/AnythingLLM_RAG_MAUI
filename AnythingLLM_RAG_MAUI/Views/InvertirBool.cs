using System.Globalization;

namespace AnythingLLM_RAG_MAUI.Views
{
    // Convierte true en false y al revés (por ejemplo, desactivar "Enviar" mientras se espera la respuesta).
    public class InvertirBool : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
    }
}
