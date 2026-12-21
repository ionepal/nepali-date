// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Checks that the string resources (values/, values-ne/, values-hi/) and the built-in copy in PickerStrings are the
// same, so the picker reads the same words whether or not an app bundle installed the language's resources.
package com.ionepal.nepalidatepicker

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import java.io.File

class PickerStringsTest {
    private fun resources(folder: String): Map<String, String> {
        // Gradle runs unit tests in the module folder (lib/).
        val file = File("src/main/res/$folder/strings.xml")
        assertTrue("missing ${file.absolutePath}", file.isFile)
        val xml = file.readText(Charsets.UTF_8)
        val result = LinkedHashMap<String, String>()
        Regex("<string name=\"([a-z_]+)\"[^>]*>([^<]*)</string>").findAll(xml).forEach {
            result[it.groupValues[1]] = it.groupValues[2]
        }
        return result
    }

    @Test
    fun resourcesMatchTheBuiltInWords() {
        for ((lang, folder) in listOf("en" to "values", "ne" to "values-ne", "hi" to "values-hi")) {
            assertEquals(lang, PickerStrings.builtIn(lang).toResourceMap(), resources(folder))
        }
    }
}
