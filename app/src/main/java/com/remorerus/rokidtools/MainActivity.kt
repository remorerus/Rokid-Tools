package com.remorerus.rokidtools

import android.app.Activity
import android.content.ComponentName
import android.content.Intent
import android.os.Build
import android.os.Bundle
import android.provider.Settings
import android.view.Gravity
import android.view.View
import android.view.ViewGroup
import android.view.WindowManager
import android.content.res.ColorStateList
import android.graphics.Color
import android.graphics.drawable.GradientDrawable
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

        // Enforce the dark presentation on the glasses, including system bars.
        window.statusBarColor = Color.BLACK
        window.navigationBarColor = Color.BLACK
        window.decorView.systemUiVisibility = 0
        window.clearFlags(WindowManager.LayoutParams.FLAG_TRANSLUCENT_STATUS or
                WindowManager.LayoutParams.FLAG_TRANSLUCENT_NAVIGATION)

        buildUi()
        refreshStatus()
    }

    private fun buildUi() {
        val root = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(18, 16, 18, 20)
            setBackgroundColor(Color.BLACK)
        }
        val title = TextView(this).apply {
            text = "ROKID TOOLS"
            textSize = 23f
            setTextColor(Color.WHITE)
            gravity = Gravity.CENTER
            setTypeface(null, android.graphics.Typeface.BOLD)
            setPadding(4, 10, 4, 6)
        }
        val subtitle = TextView(this).apply {
            text = "Утилиты и диагностика Rokid RG"
            textSize = 13f
            gravity = Gravity.CENTER
            setTextColor(0xFFBDBDBD.toInt())
            setPadding(4, 0, 4, 14)
        }
        statusView = TextView(this).apply {
            textSize = 13f
            setTextColor(Color.WHITE)
            setPadding(12, 12, 12, 12)
            setBackground(
                GradientDrawable().apply {
                    setColor(0xFF1E1E1E.toInt())
                    cornerRadius = 10f
                    setStroke(1, 0xFF424242.toInt())
                }
            )
        }
        root.addView(title)
        root.addView(subtitle)
        root.addView(statusView, LinearLayout.LayoutParams(-1, -2).apply { bottomMargin = 12 })

        addButton(root, "Настройки устройства", ::openDeviceSettings)
        addButton(root, "Обновить состояние", ::refreshStatus)
        addButton(root, "Запустить фоновую диагностику", ::startDiagnosticMonitor)
        addButton(root, "Остановить фоновую диагностику", ::stopDiagnosticMonitor)
        addButton(root, "Отладка по Wi-Fi (ADB)", ::openWirelessDebugging)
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
            setBackgroundColor(Color.BLACK)
            addView(root)
        }
        setContentView(scroll)
    }

    private fun addButton(parent: LinearLayout, label: String, action: () -> Unit) {
        val button = Button(this).apply {
            text = label
            isAllCaps = false
            textSize = 14f
            setTextColor(Color.WHITE)
            backgroundTintList = ColorStateList.valueOf(0xFF303030.toInt())
            minHeight = 46
            setPadding(14, 8, 14, 8)
            setOnClickListener { action() }
        }
        parent.addView(button, LinearLayout.LayoutParams(
            ViewGroup.LayoutParams.MATCH_PARENT,
            ViewGroup.LayoutParams.WRAP_CONTENT
        ).apply { bottomMargin = 5 })
    }

    private fun startDiagnosticMonitor() {
        try {
            val intent = Intent(this, DiagnosticMonitorService::class.java)
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) startForegroundService(intent) else startService(intent)
            Toast.makeText(this, "Фоновая диагностика запущена. Она продолжит работу после закрытия экрана приложения.", Toast.LENGTH_LONG).show()
        } catch (e: Exception) {
            Toast.makeText(this, "Не удалось запустить диагностику: ${e.message}", Toast.LENGTH_LONG).show()
        }
    }

    private fun stopDiagnosticMonitor() {
        // Route stop through onStartCommand so the service can record the stop event.
        val intent = Intent(this, DiagnosticMonitorService::class.java).setAction(DiagnosticMonitorService.ACTION_STOP)
        try {
            startService(intent)
            Toast.makeText(this, "Остановка фоновой диагностики запрошена", Toast.LENGTH_SHORT).show()
        } catch (e: Exception) {
            Toast.makeText(this, "Не удалось отправить команду остановки: ${e.message}", Toast.LENGTH_LONG).show()
        }
    }

    private fun openDeviceSettings() {
        openSettings(Settings.ACTION_SETTINGS)
    }

    private fun openSettings(action: String) {
        try {
            startActivity(Intent(action))
        } catch (e: Exception) {
            Toast.makeText(this, "Не удалось открыть раздел: ${e.message}", Toast.LENGTH_LONG).show()
        }
    }

    private fun openWirelessDebugging() {
        try {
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
            Toast.makeText(this, "Прямой переход недоступен: ${e.message}", Toast.LENGTH_LONG).show()
            openSettings(Settings.ACTION_APPLICATION_DEVELOPMENT_SETTINGS)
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
