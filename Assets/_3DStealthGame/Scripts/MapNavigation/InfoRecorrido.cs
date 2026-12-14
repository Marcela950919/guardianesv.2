using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// Información histórica y cultural de los ocho puntos del mapa
/// ("Guardianes del Carnaval: entre la tradición y la transformación").
/// Sale en la tarjeta al terminar cada punto y en el resumen final del recorrido.
/// Para cambiar un texto, edítalo aquí. Los párrafos se separan con \n\n.
/// </summary>
public static class InfoRecorrido
{
    public struct Info
    {
        public string titulo;
        public string texto;
        public string resumen; // versión corta para la ventana del final del recorrido
        public Info(string titulo, string texto) { this.titulo = titulo; this.texto = texto; resumen = Resumenes.TryGetValue(titulo, out var r) ? r : texto; }
    }

    // resúmenes cortos (uno o dos renglones) para la ventana "Esta es la información de tu recorrido".
    // La clave es el título completo del punto. Para cambiar un resumen, edítalo aquí.
    static readonly Dictionary<string, string> Resumenes = new Dictionary<string, string>
    {
        ["Calle del Colorado – Arcoíris en el Asfalto"] =
            "Cada 28 de diciembre, desde 1996, niños y adultos pintan las calles con tizas de colores. Es una forma de cambiar el juego con agua por arte, sin olvidar la memoria de la Navidad Negra de 1822.",
        ["INEM – El inicio de la Senda del Carnaval"] =
            "Aquí empieza la Senda del Carnaval, el camino por donde desfilan carrozas, comparsas, murgas y disfraces que artesanos y artistas preparan durante meses.",
        ["Casona Taminango – Memoria de nuestras tradiciones"] =
            "Casa colonial de cerca de 1623, hoy Museo de Artes y Tradiciones Populares. Guarda oficios de Nariño como el barniz de Pasto (mopa-mopa), la talla en madera y los tejidos.",
        ["Parque Nariño – El corazón de la ciudad"] =
            "Antigua Plaza de la Constitución, lleva el nombre de Antonio Nariño desde 1911. En Carnaval es el gran punto de encuentro para compartir música, juegos y alegría.",
        ["Museo del Carnaval – La memoria de nuestra fiesta"] =
            "Abierto desde el año 2000 en el Centro Cultural Pandiaco, conserva años viejos, disfraces, carrozas y otras obras que muestran el ingenio de los artistas del Carnaval.",
        ["Plaza del Carnaval – Un espacio para nuestra identidad"] =
            "Construida en 2004 en el sector Veinte de Julio para que el Carnaval tuviera un lugar propio. Es parte de la Senda y punto de encuentro de artesanos y comunidad.",
        ["Concha Acústica Agustín Agualongo – La voz que representa nuestro Carnaval"] =
            "Escenario cultural donde se elige y corona a la Reina del Carnaval, quien representa a Pasto y ayuda a dar a conocer sus tradiciones y a sus artistas.",
        ["Estadio Libertad – El final de la Senda, el comienzo de la memoria"] =
            "Final de la Senda del Carnaval. El 6 de enero, en el Desfile Magno, llegan las carrozas monumentales: el fruto de meses de trabajo de toda una comunidad.",
    };

    // la clave es el nombre del punto sin tildes, espacios ni mayúsculas
    static readonly Dictionary<string, Info> s_Info = new Dictionary<string, Info>
   {
    ["colorado"] = new Info("Calle del Colorado – Arcoíris en el Asfalto",
        "La Calle del Colorado es reconocida por ser uno de los escenarios de una tradición que transforma el espacio público en una expresión artística: Arcoíris en el Asfalto.\n\n" +
        "Tradicionalmente, el 28 de diciembre, Día de los Santos Inocentes, los pastusos celebraban jugando con agua. Con el tiempo surgió la búsqueda de alternativas para disfrutar esta fecha de otra manera; así nació Arcoíris en el Asfalto, impulsada por gestores culturales como Yury Rosero y Álvaro Reyes, que comenzó a tomar forma en 1996. Desde entonces, niños, jóvenes y adultos usan tizas de colores para convertir las calles en lienzos con personajes, sueños, tradiciones y cultura popular.\n\n" +
        "Esta fecha también invita a recordar la Navidad Negra de 1822, uno de los episodios más dolorosos de la historia de Pasto, cuando la ciudad sufrió la violencia de las tropas republicanas. Aunque Arcoíris en el Asfalto no nació como consecuencia directa de ese hecho, ambos forman parte de la memoria histórica de la ciudad, recordando que las tradiciones pueden transformarse sin perder su esencia y que el arte expresa nuestra identidad."),

    ["inem"] = new Info("INEM – El inicio de la Senda del Carnaval",
        "El sector del INEM es uno de los puntos de referencia para comprender el recorrido de la Senda del Carnaval, el camino por el que transitan las diferentes manifestaciones artísticas durante las celebraciones.\n\n" +
        "La Senda reúne el esfuerzo de cientos de artesanos, músicos, danzantes y cultores que trabajan durante meses para preparar sus presentaciones. Por ella desfilan carrozas monumentales, comparsas, murgas, disfraces individuales y colectivos coreográficos, donde cada creación cuenta historias, expresa sentimientos y comparte la imaginación de los artistas con la comunidad.\n\n" +
        "Más que un recorrido por las calles de Pasto, es un espacio donde se encuentran generaciones, conocimientos y expresiones culturales que mantienen viva la celebración, llevando a las calles el trabajo de meses realizado en los talleres para convertirse en una fiesta compartida por pastusos y visitantes."),

    ["museotaminango"] = new Info("Casona Taminango – Memoria de nuestras tradiciones",
        "La Casona Taminango es una de las construcciones históricas más antiguas de San Juan de Pasto. Su origen se remonta aproximadamente a 1623 y constituye un importante ejemplo de la arquitectura colonial de la región.\n\n" +
        "En 1971 fue declarada Monumento Nacional y, tras un proceso de recuperación y restauración, abrió sus puertas como Museo de Artes y Tradiciones Populares en 1989. Allí se conservan muestras del saber artesanal de Nariño, como el barniz de Pasto o mopa-mopa, la talla y el torno en madera, los tejidos, la paja toquilla, la herrería y la pailería, transmitidos de generación en generación.\n\n" +
        "Su importancia para la cultura pastusa está en mostrar que nuestra identidad no se construyó solo a través de las fiestas, sino también mediante los oficios, conocimientos y expresiones artísticas de nuestros antepasados, manteniendo viva la memoria de Nariño."),

    ["parquenarino"] = new Info("Parque Nariño – El corazón de la ciudad",
        "El Parque Nariño, también conocido como Plaza de Nariño, es uno de los lugares más representativos de San Juan de Pasto y ha sido espacio de encuentro para la comunidad y escenario de acontecimientos sociales, políticos, religiosos y culturales.\n\n" +
        "Antiguamente era llamado Plaza de la Constitución y constituía el centro de la vida pública, rodeado por instituciones como el antiguo cabildo y el templo de San Juan Bautista. En 1911, con motivo del centenario de la independencia, se instaló en el centro de la plaza el monumento a Antonio Nariño, que le dio su nombre actual.\n\n" +
        "Durante el Carnaval de Negros y Blancos, el parque se convierte en un espacio de encuentro para propios y visitantes, donde se reúnen para compartir, disfrutar de la música, participar en los juegos tradicionales y vivir la alegría de construir el Carnaval en las calles."),

    ["museocarnaval"] = new Info("Museo del Carnaval – La memoria de nuestra fiesta",
        "El Museo del Carnaval está dedicado a conservar y compartir la memoria artística y cultural del Carnaval de Negros y Blancos. Fue inaugurado el 20 de diciembre del año 2000 en el Centro Cultural Pandiaco, surgido de una iniciativa institucional junto a gestores culturales y maestros artesanos para preservar las expresiones de esta celebración.\n\n" +
        "En sus salas se representan manifestaciones como los años viejos, los disfraces individuales, las murgas, las comparsas, los mascarones, la Familia Castañeda, el Carnavalito y las monumentales carrozas.\n\n" +
        "Cada pieza muestra el ingenio, la creatividad y los procesos de creación de los artistas, cumpliendo la labor fundamental de mantener viva la memoria de quienes han construido el Carnaval para que las nuevas generaciones la conozcan, valoren y continúen."),

    ["plazacarnaval"] = new Info("Plaza del Carnaval – Un espacio para nuestra identidad",
        "La Plaza del Carnaval y la Cultura es uno de los espacios urbanos más representativos de la celebración en San Juan de Pasto. Fue construida en 2004 dentro de un proyecto de recuperación cultural, física y social del sector Veinte de Julio, ligado al reconocimiento y fortalecimiento del Carnaval de Negros y Blancos como patrimonio cultural.\n\n" +
        "Este espacio se pensó para que la fiesta tuviera un lugar propio y condiciones adecuadas para sus manifestaciones. Como parte de la Senda del Carnaval, reúne la creatividad de los artesanos, la participación comunitaria y la llegada de visitantes, recordando que el Carnaval transforma tanto a las personas como a los espacios públicos de la ciudad."),

    ["conchaacustica"] = new Info("Concha Acústica Agustín Agualongo – La voz que representa nuestro Carnaval",
        "La Concha Acústica Agustín Agualongo es uno de los escenarios culturales de San Juan de Pasto, utilizado para encuentros musicales, presentaciones artísticas y diversos eventos culturales, y escenario clave del Carnaval de Negros y Blancos para la elección y coronación de la Reina del Carnaval.\n\n" +
        "La figura de la Reina representa mucho más que una corona: asume el compromiso de promover y difundir las tradiciones, la cultura y la identidad de Pasto ante quienes visitan la ciudad.\n\n" +
        "Ser Reina del Carnaval implica una responsabilidad cultural: compartir costumbres, dar a conocer el trabajo de los artistas y transmitir el orgullo por esta tierra, haciendo de la corona un símbolo de representación, compromiso y amor por las tradiciones."),

    ["estadiolibertad"] = new Info("Estadio Libertad – El final de la Senda, el comienzo de la memoria",
        "El Estadio Departamental Libertad es uno de los escenarios deportivos más importantes de San Juan de Pasto y adquiere un sentido especial en el Carnaval de Negros y Blancos al ser el punto final de referencia de la Senda del Carnaval.\n\n" +
        "El 6 de enero, Día de Blancos, se celebra el Desfile Magno, donde las calles se llenan de arte, música, danzas y expresiones culturales. Allí destacan las carrozas monumentales —elaboradas durante meses con imaginación, figuras, colores y movimiento—, junto a comparsas, murgas, disfraces individuales y colectivos coreográficos.\n\n" +
        "Llegar al final de la Senda significa reconocer el esfuerzo de toda una comunidad y comprender que, cuando termina el desfile, las historias, recuerdos y el legado de los artesanos permanecen en la memoria de Pasto."),
};

    static InfoRecorrido()
    {
        // otros nombres con los que puede aparecer el mismo punto
        s_Info["calledelcolorado"] = s_Info["colorado"];
        s_Info["casonataminango"] = s_Info["museotaminango"];
        s_Info["plazadelcarnaval"] = s_Info["plazacarnaval"];
        s_Info["museodelcarnaval"] = s_Info["museocarnaval"];
    }

    /// <summary>Busca la información de un punto por cualquiera de sus nombres.</summary>
    public static bool Buscar(out Info info, params string[] nombres)
    {
        foreach (var n in nombres)
            if (s_Info.TryGetValue(Normalizar(n), out info)) return true;
        info = default;
        return false;
    }

    /// <summary>Quita tildes, espacios y mayúsculas: "Parque Nariño" y "ParqueNarino" quedan iguales.</summary>
    public static string Normalizar(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder();
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
        }
        return sb.ToString();
    }
}
