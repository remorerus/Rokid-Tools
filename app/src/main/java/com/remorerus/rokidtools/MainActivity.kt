package com.remorerus.rokidtools

import android.app.Activity
import android.content.ComponentName
import android.content.Intent
import android.os.Build
import android.os.Bundle
import android.provider.Settings
import android.view.Gravity
import android.view.ViewGroup
import android.widget.Button
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView
import android.widget.Toast
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

class MainActivity : Activity() {
    private lateinit var statusView: TextView
    private val reportDate = SimpleDateFormat("yyyy-MM-dd HH:mm:ss", Locale.US)

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        window.statusBarColor = 0xFF000000.toInt()
        window.navigationBarColor = 0xFF000000.toInt()
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            window.decorView.systemUiVisibility = 0
        }
        buildUi()
        refreshStatus()
    }

    private fun buildUi() {
        val root = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(18, 16, 18, 20)
            setBackgroundColor(0xFF000000.toInt())
        }
        val title = TextView(this).apply {
            text = "ROKID TOOLS"
            textSize = 23f
            setTextColor(0xFFFFFFFF.toInt())
            gravity = Gravity.CENTER
            setPadding(4, 8, 4, 4)
        }
        val subtitle = TextView(this).apply {
            text = "Утилиты и диагностика Rokid RG"
            textSize = 13f
            gravity = Gravity.CENTER
            setTextColor(0xFFB8EFFF.toInt())
            setPadding(4, 0, 4, 14)
        }
        statusView = TextView(this).apply {
            textSize = 13f
            setTextColor(0xFFFFFFFF.toInt())
            setPadding(12, 12, 12, 12)
            setBackgroundColor(0xFF000000.toInt())
        }
        root.addView(title)
        root.addView(subtitle)
        root.addView(statusView, LinearLayout.LayoutParams(-1, -2).apply { bottomMargin = 12 })

        addButton(root, "Отладка по Wi-Fi (ADB)", ::openWirelessDebugging)
        addButton(root, "Системные настройки") { openSettings(Settings.ACTION_SETTINGS) }
        addButton(root, "Обновить состояние", ::refreshStatus)
        addButton(root, "Параметры разработчика") { openSettings(Settings.ACTION_APPLICATION_DEVELOPMENT_SETTINGS) }
        addButton(root, "Специальные возможности") { openSettings(Settings.ACTION_ACCESSIBILITY_SETTINGS) }
        addButton(root, "Приложения") { openSettings(Settings.ACTION_MANAGE_APPLICATIONS_SETTINGS) }
        addButton(root, "Wi-Fi") { openSettings(Settings.ACTION_WIFI_SETTINGS) }
        addButton(root, "Bluetooth") { openSettings(Settings.ACTION_BLUETOOTH_SETTINGS) }
        addButton(root, "Энергосбережение") { openSettings(Settings.ACTION_BATTERY_SAVER_SETTINGS) }
        addButton(root, "Информация об устройстве") { openSettings(Settings.ACTION_DEVICE_INFO_SETTINGS) }
        addButton(root, "Экран") { openSettings(Settings.ACTION_DISPLAY_SETTINGS) }
        addButton(root, "Звук") { openSettings(Settings.ACTION_SOUND_SETTINGS) }
        addButton(root, "Способы ввода") { openSettings(Settings.ACTION_INPUT_METHOD_SETTINGS) }
        addButton(root, "Дата и время") { openSettings(Settings.ACTION_DATE_SETTINGS) }
        addButton(root, "Скопировать диагностический отчёт") { copyReport() }

        val scroll = ScrollView(this).apply {
            isFillViewport = true
            setBackgroundColor(0xFF000000.toInt())
            isVerticalScrollBarEnabled = false
            addView(root)
        }
        setContentView(scroll)
    }

    private fun addButton(parent: LinearLayout, label: String, action: () -> Unit) {
        val button = TextView(this).apply {
            text = label
            textSize = 16f
            setTextColor(0xFFFFFFFF.toInt())
            gravity = Gravity.CENTER_VERTICAL
            setPadding(dp(16), dp(13), dp(16), dp(13))
            minHeight = dp(52)
            isClickable = true
            isFocusable = true
            isFocusableInTouchMode = false
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
                isDefaultFocusHighlightEnabled = false
            }
            // Никакой системной серой заливки: рамка отображается только у пункта
            // с текущим фокусом (в том числе при навигации джойстиком).
            background = android.graphics.drawable.GradientDrawable().apply {
                setColor(0xFF000000.toInt())
                cornerRadius = dp(5).toFloat()
            }
            setOnFocusChangeListener { view, hasFocus ->
                val outline = android.graphics.drawable.GradientDrawable().apply {
                    setColor(0xFF000000.toInt())
                    cornerRadius = dp(5).toFloat()
                    if (hasFocus) {
                        setStroke(dp(2), 0xFF00E5FF.toInt())
                    }
                }
                view.background = outline
                setTextColor(if (hasFocus) 0xFF00E5FF.toInt() else 0xFFFFFFFF.toInt())
            }
            setOnClickListener { action() }
        }
        parent.addView(button, LinearLayout.LayoutParams(
            ViewGroup.LayoutParams.MATCH_PARENT,
            ViewGroup.LayoutParams.WRAP_CONTENT
        ).apply { bottomMargin = dp(7) })
    }

    private fun dp(value: Int): Int =
        (value * resources.displayMetrics.density).toInt()

    private fun openSettings(action: String) {
        try {
            startActivity(Intent(action))
        } catch (e: Exception) {
            Toast.makeText(this, "Не удалось открыть раздел: ${e.message}", Toast.LENGTH_LONG).show()
        }
    }

    private fun openWirelessDebugging() {
        try {
            // Проверенный на Rokid маршрут: открыть настройки именно плитки Wireless Debugging.
            // Не заменять на ACTION_APPLICATION_DEVELOPMENT_SETTINGS: он ведёт лишь в общий раздел.
            // Символы $ в именах системных компонентов должны оставаться буквальными.
            val intent = Intent("android.service.quicksettings.action.QS_TILE_PREFERENCES").apply {
                component = ComponentName(
                    "com.android.settings",
                    "com.android.settings.Settings\$DevelopmentSettingsDashboardActivity"
                )
                putExtra(
                    "android.intent.extra.COMPONENT_NAME",
                    ComponentName(
                        "com.android.settings",
                        "com.android.settings.development.qstile.DevelopmentTiles\$WirelessDebugging"
                    )
                )
            }
            startActivity(intent)
        } catch (e: Exception) {
            Toast.makeText(
                this,
                "Не удалось открыть страницу Wireless Debugging: \${e.message}",
                Toast.LENGTH_LONG
            ).show()
        }
    }
    private fun refreshStatus() {
        val lines = listOf(
            "Устройство: ${Build.MODEL}",
            "Производитель: ${Build.MANUFACTURER}",
            "Android: ${Build.VERSION.RELEASE} (SDK ${Build.VERSION.SDK_INT})",
            "Сборка: ${Build.DISPLAY}",
            "Прошивка: ${Build.FINGERPRINT}",
            "ADB: ${readGlobal("adb_enabled")}",
            "Wi-Fi: ${readGlobal("wifi_on")}",
            "Спец. возможности: ${readAccessibilityState()}"
        )
        statusView.text = lines.joinToString("\n")
    }

    private fun readGlobal(key: String): String = try {
        Settings.Global.getString(contentResolver, key) ?: "нет данных / доступ ограничен"
    } catch (_: Exception) {
        "нет данных / доступ ограничен"
    }

    private fun readAccessibilityState(): String = try {
        val enabled = Settings.Secure.getInt(contentResolver, Settings.Secure.ACCESSIBILITY_ENABLED, 0)
        if (enabled == 1) "включены (детали служб могут быть недоступны)" else "выключены"
    } catch (_: Exception) {
        "нет данных / доступ ограничен"
    }

    private fun makeReport(): String {
        val now = reportDate.format(Date())
        return buildString {
            appendLine("Rokid Tools diagnostic report")
            appendLine("Time: $now")
            appendLine("Device: ${Build.MANUFACTURER} ${Build.MODEL}")
            appendLine("Android: ${Build.VERSION.RELEASE} / SDK ${Build.VERSION.SDK_INT}")
            appendLine("Build: ${Build.DISPLAY}")
            appendLine("Fingerprint: ${Build.FINGERPRINT}")
            appendLine("ADB enabled: ${readGlobal("adb_enabled")}")
            appendLine("Wi-Fi setting: ${readGlobal("wifi_on")}")
            appendLine("Accessibility: ${readAccessibilityState()}")
            appendLine()
            appendLine("Note: this app does not read Logcat or inspect other apps' private processes.")
            appendLine("Some system settings may be hidden by Android permissions.")
        }
    }

    private fun copyReport() {
        val clipboard = getSystemService(CLIPBOARD_SERVICE) as android.content.ClipboardManager
        clipboard.setPrimaryClip(android.content.ClipData.newPlainText("Rokid Tools report", makeReport()))
        Toast.makeText(this, "Диагностический отчёт скопирован", Toast.LENGTH_SHORT).show()
    }

    override fun onResume() {
        super.onResume()
        if (::statusView.isInitialized) refreshStatus()
    }
}
