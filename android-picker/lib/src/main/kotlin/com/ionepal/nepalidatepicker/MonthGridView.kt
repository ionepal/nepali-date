// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker

import android.content.Context
import android.graphics.Canvas
import android.graphics.Paint
import android.graphics.Rect
import android.graphics.RectF
import android.graphics.Typeface
import android.os.Bundle
import android.view.KeyEvent
import android.view.MotionEvent
import android.view.View
import android.view.accessibility.AccessibilityEvent
import androidx.core.view.ViewCompat
import androidx.core.view.accessibility.AccessibilityNodeInfoCompat
import androidx.customview.widget.ExploreByTouchHelper
import kotlin.math.min
import kotlin.math.roundToInt

/**
 * The custom-drawn grid of [NepaliCalendarView]: weekday headings and 6 × 7 day cells, or 4 × 3 months / years.
 * One View draws all 42 cells (no child views per day), and an [ExploreByTouchHelper] exposes every cell to
 * TalkBack as a virtual view with its own name ("Monday, 1 Baisakh 2082"), state and click action.
 * The host computes the cell models (PickerLogic) and handles clicks and keys.
 */
internal class MonthGridView(context: Context) : View(context) {
    var pickerTheme: NepaliPickerTheme? = null
        set(value) {
            field = value
            boldTypeface = Typeface.create(value?.typeface ?: Typeface.DEFAULT, Typeface.BOLD)
            requestLayout()
            invalidate()
        }
    var mode: ViewMode = ViewMode.DAYS
    var weekdays: List<WeekdayHeader> = emptyList()
    var dayCells: List<DayCellModel> = emptyList()
    var choiceCells: List<ChoiceCellModel> = emptyList()
    /** Cell with keyboard focus (drawn with a ring while the view is focused), -1 for none. */
    var focusIndex: Int = -1
    /** Accessible description of the whole grid (the title). */
    var gridLabel: String = ""
    var onCellClick: (Int) -> Unit = {}
    var onKey: (Int, KeyEvent) -> Boolean = { _, _ -> false }

    private val density = resources.displayMetrics.density
    private val fillPaint = Paint(Paint.ANTI_ALIAS_FLAG)
    private val strokePaint = Paint(Paint.ANTI_ALIAS_FLAG).apply { style = Paint.Style.STROKE }
    private val textPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply { textAlign = Paint.Align.CENTER }
    private val smallPaint = Paint(Paint.ANTI_ALIAS_FLAG)
    private val cellRect = RectF()
    private val boundsRect = Rect()
    private var boldTypeface: Typeface = Typeface.DEFAULT_BOLD
    private var pressedIndex = -1
    private val touchHelper = GridAccessibilityHelper()

    init {
        isFocusable = true
        ViewCompat.setAccessibilityDelegate(this, touchHelper)
        importantForAccessibility = View.IMPORTANT_FOR_ACCESSIBILITY_YES
    }

    /** Call after the models change: redraws and tells accessibility services. */
    fun modelChanged() {
        invalidate()
        touchHelper.invalidateRoot()
    }

    private val cellSize: Float get() = pickerTheme?.cellSize ?: (48f * density)
    private val headerHeight: Float get() = (cellSize * 0.7f).coerceAtLeast(24f * density)
    private val contentWidth: Float get() = (width - paddingLeft - paddingRight).toFloat()
    private val contentHeight: Float get() = (height - paddingTop - paddingBottom).toFloat()

    val itemCount: Int get() = if (mode == ViewMode.DAYS) PickerLogic.DAY_CELLS else PickerLogic.CHOICE_CELLS

    override fun onMeasure(widthMeasureSpec: Int, heightMeasureSpec: Int) {
        val w = (cellSize * 7).roundToInt() + paddingLeft + paddingRight
        val h = (headerHeight + cellSize * 6).roundToInt() + paddingTop + paddingBottom
        setMeasuredDimension(View.resolveSize(w, widthMeasureSpec), View.resolveSize(h, heightMeasureSpec))
    }

    // ------------------------------------------------------------------ geometry

    fun cellBounds(index: Int, out: RectF) {
        if (mode == ViewMode.DAYS) {
            val cw = contentWidth / 7f
            val ch = (contentHeight - headerHeight) / 6f
            val l = paddingLeft + (index % 7) * cw
            val t = paddingTop + headerHeight + (index / 7) * ch
            out.set(l, t, l + cw, t + ch)
        } else {
            val cw = contentWidth / 3f
            val ch = contentHeight / 4f
            val l = paddingLeft + (index % 3) * cw
            val t = paddingTop + (index / 3) * ch
            out.set(l, t, l + cw, t + ch)
        }
    }

    fun indexAt(x: Float, y: Float): Int {
        val lx = x - paddingLeft
        var ly = y - paddingTop
        if (lx < 0f || lx >= contentWidth || contentWidth <= 0f) return -1
        if (mode == ViewMode.DAYS) {
            ly -= headerHeight
            val ch = (contentHeight - headerHeight) / 6f
            if (ly < 0f || ch <= 0f) return -1
            val row = (ly / ch).toInt()
            val col = (lx / (contentWidth / 7f)).toInt()
            if (row !in 0..5 || col !in 0..6) return -1
            return row * 7 + col
        }
        val ch = contentHeight / 4f
        if (ly < 0f || ch <= 0f) return -1
        val row = (ly / ch).toInt()
        val col = (lx / (contentWidth / 3f)).toInt()
        if (row !in 0..3 || col !in 0..2) return -1
        return row * 3 + col
    }

    fun isVisibleCell(index: Int): Boolean =
        if (mode == ViewMode.DAYS) dayCells.getOrNull(index)?.visible == true else choiceCells.getOrNull(index)?.visible == true

    private fun isEnabledCell(index: Int): Boolean =
        if (mode == ViewMode.DAYS) dayCells.getOrNull(index)?.enabled == true else choiceCells.getOrNull(index)?.enabled == true

    private fun isSelectedCell(index: Int): Boolean =
        if (mode == ViewMode.DAYS) dayCells.getOrNull(index)?.isSelected == true else choiceCells.getOrNull(index)?.isSelected == true

    fun labelOf(index: Int): String =
        (if (mode == ViewMode.DAYS) dayCells.getOrNull(index)?.label else choiceCells.getOrNull(index)?.label).orEmpty()

    // ------------------------------------------------------------------ drawing

    override fun onDraw(canvas: Canvas) {
        super.onDraw(canvas)
        val t = pickerTheme ?: return
        if (mode == ViewMode.DAYS) drawDays(canvas, t) else drawChoices(canvas, t)
    }

    private fun baseline(cy: Float, p: Paint): Float = cy - (p.descent() + p.ascent()) / 2f

    private fun drawDays(canvas: Canvas, t: NepaliPickerTheme) {
        val cw = contentWidth / 7f
        val regular = t.typeface ?: Typeface.DEFAULT
        textPaint.typeface = regular
        textPaint.textSize = t.fontSize * 0.85f
        for (i in weekdays.indices) {
            val h = weekdays[i]
            textPaint.color = if (h.isWeekend) t.weekendColor else t.mutedTextColor
            val cx = paddingLeft + cw * i + cw / 2f
            val cy = paddingTop + headerHeight / 2f
            canvas.drawText(h.short, cx, baseline(cy, textPaint), textPaint)
        }

        val showFocus = isFocused && focusIndex >= 0
        for (i in dayCells.indices) {
            val c = dayCells[i]
            if (!c.visible) continue
            cellBounds(i, cellRect)
            val cx = cellRect.centerX()
            val cy = cellRect.centerY()
            // With an AD day number in the top-right corner the circle is smaller, so the ring of today and the
            // selection circle do not run through that number.
            val r = if (c.adText != null) {
                min(cellRect.width(), cellRect.height()) * 0.34f
            } else {
                min(cellRect.width(), cellRect.height()) / 2f - 2f * density
            }
            if (r <= 0f) continue

            fillPaint.color = t.rangeColor
            if (c.isInRange) {
                canvas.drawRect(cellRect.left, cy - r, cellRect.right, cy + r, fillPaint)
            } else if (c.isRangeStart && !c.isRangeEnd) {
                canvas.drawRect(cx, cy - r, cellRect.right, cy + r, fillPaint)
            } else if (c.isRangeEnd && !c.isRangeStart) {
                canvas.drawRect(cellRect.left, cy - r, cx, cy + r, fillPaint)
            }

            if (c.isSelected) {
                fillPaint.color = t.primaryColor
                canvas.drawCircle(cx, cy, r, fillPaint)
            } else if (c.isToday) {
                strokePaint.color = t.todayBorderColor
                strokePaint.strokeWidth = 1.5f * density
                canvas.drawCircle(cx, cy, r - strokePaint.strokeWidth / 2f, strokePaint)
            }
            if (showFocus && i == focusIndex) {
                strokePaint.color = if (c.isSelected) t.onPrimaryColor else t.primaryColor
                strokePaint.strokeWidth = 2f * density
                canvas.drawCircle(cx, cy, r - 3f * density, strokePaint)
            }

            val decoTextColor = c.decoration?.textColor
            textPaint.textSize = t.fontSize
            textPaint.typeface = if (c.isToday || c.isSelected) boldTypeface else regular
            textPaint.color = when {
                c.isSelected -> t.onPrimaryColor
                !c.enabled -> t.disabledColor
                !c.inMonth -> t.mutedTextColor
                decoTextColor != null -> decoTextColor
                c.isWeekend -> t.weekendColor
                else -> t.textColor
            }
            canvas.drawText(c.text, cx, baseline(cy, textPaint), textPaint)

            val ad = c.adText
            if (ad != null) {
                smallPaint.typeface = regular
                smallPaint.textAlign = Paint.Align.RIGHT
                smallPaint.textSize = t.fontSize * 0.55f
                smallPaint.color = t.mutedTextColor // drawn outside the selection circle
                canvas.drawText(ad, cellRect.right - 3f * density, cellRect.top + smallPaint.textSize + 2f * density, smallPaint)
            }

            val label = c.decoration?.label
            val dot = c.decoration?.dotColor
            if (!label.isNullOrEmpty()) {
                smallPaint.typeface = regular
                smallPaint.textAlign = Paint.Align.CENTER
                smallPaint.textSize = t.fontSize * 0.5f
                smallPaint.color = if (c.isSelected) t.onPrimaryColor else (dot ?: t.mutedTextColor)
                canvas.drawText(label, cx, cellRect.bottom - 2f * density, smallPaint)
            } else if (dot != null) {
                fillPaint.color = if (c.isSelected) t.onPrimaryColor else dot
                canvas.drawCircle(cx, cy + r * 0.62f, 2f * density, fillPaint)
            }
        }
    }

    private fun drawChoices(canvas: Canvas, t: NepaliPickerTheme) {
        val regular = t.typeface ?: Typeface.DEFAULT
        val inset = 4f * density
        val showFocus = isFocused && focusIndex >= 0
        textPaint.textSize = t.fontSize
        for (i in choiceCells.indices) {
            val c = choiceCells[i]
            if (!c.visible) continue
            cellBounds(i, cellRect)
            cellRect.inset(inset, inset)
            val radius = min(t.borderRadius, cellRect.height() / 2f)
            if (c.isSelected) {
                fillPaint.color = t.primaryColor
                canvas.drawRoundRect(cellRect, radius, radius, fillPaint)
            } else if (c.isCurrent) {
                strokePaint.color = t.todayBorderColor
                strokePaint.strokeWidth = 1.5f * density
                canvas.drawRoundRect(cellRect, radius, radius, strokePaint)
            }
            if (showFocus && i == focusIndex) {
                strokePaint.color = if (c.isSelected) t.onPrimaryColor else t.primaryColor
                strokePaint.strokeWidth = 2f * density
                cellRect.inset(3f * density, 3f * density)
                canvas.drawRoundRect(cellRect, radius, radius, strokePaint)
                cellRect.inset(-3f * density, -3f * density)
            }
            textPaint.typeface = if (c.isSelected || c.isCurrent) boldTypeface else regular
            textPaint.color = when {
                c.isSelected -> t.onPrimaryColor
                !c.enabled -> t.disabledColor
                else -> t.textColor
            }
            canvas.drawText(c.text, cellRect.centerX(), baseline(cellRect.centerY(), textPaint), textPaint)
        }
    }

    // ------------------------------------------------------------------ input

    override fun onTouchEvent(event: MotionEvent): Boolean {
        if (!isEnabled) return false
        when (event.actionMasked) {
            MotionEvent.ACTION_DOWN -> pressedIndex = indexAt(event.x, event.y)
            MotionEvent.ACTION_UP -> {
                val index = indexAt(event.x, event.y)
                val pressed = pressedIndex
                pressedIndex = -1
                if (index >= 0 && index == pressed) {
                    performClick()
                    clickCell(index)
                }
            }
            MotionEvent.ACTION_CANCEL -> pressedIndex = -1
        }
        return true
    }

    override fun performClick(): Boolean = super.performClick()

    private fun clickCell(index: Int) {
        if (!isVisibleCell(index)) return
        onCellClick(index)
        if (index < itemCount && isVisibleCell(index)) {
            touchHelper.sendEventForVirtualView(index, AccessibilityEvent.TYPE_VIEW_CLICKED)
        }
    }

    override fun onKeyDown(keyCode: Int, event: KeyEvent): Boolean =
        (isEnabled && onKey(keyCode, event)) || super.onKeyDown(keyCode, event)

    override fun onFocusChanged(gainFocus: Boolean, direction: Int, previouslyFocusedRect: Rect?) {
        super.onFocusChanged(gainFocus, direction, previouslyFocusedRect)
        invalidate()
    }

    override fun dispatchHoverEvent(event: MotionEvent): Boolean =
        touchHelper.dispatchHoverEvent(event) || super.dispatchHoverEvent(event)

    /** Lets TalkBack follow the keyboard focus. */
    fun announceFocus() {
        if (focusIndex >= 0 && isVisibleCell(focusIndex)) {
            touchHelper.invalidateVirtualView(focusIndex)
            touchHelper.sendEventForVirtualView(focusIndex, AccessibilityEvent.TYPE_VIEW_FOCUSED)
        }
    }

    // ------------------------------------------------------------------ accessibility

    private inner class GridAccessibilityHelper : ExploreByTouchHelper(this@MonthGridView) {
        override fun getVirtualViewAt(x: Float, y: Float): Int {
            val index = indexAt(x, y)
            return if (index >= 0 && isVisibleCell(index)) index else ExploreByTouchHelper.INVALID_ID
        }

        override fun getVisibleVirtualViews(virtualViewIds: MutableList<Int>) {
            for (i in 0 until itemCount) if (isVisibleCell(i)) virtualViewIds.add(i)
        }

        override fun onPopulateEventForVirtualView(virtualViewId: Int, event: AccessibilityEvent) {
            event.contentDescription = labelOf(virtualViewId).ifEmpty { " " }
        }

        override fun onPopulateNodeForHost(node: AccessibilityNodeInfoCompat) {
            node.contentDescription = gridLabel
            val rows = if (mode == ViewMode.DAYS) 6 else 4
            val cols = if (mode == ViewMode.DAYS) 7 else 3
            node.setCollectionInfo(AccessibilityNodeInfoCompat.CollectionInfoCompat.obtain(rows, cols, false))
        }

        @Suppress("DEPRECATION")
        override fun onPopulateNodeForVirtualView(virtualViewId: Int, node: AccessibilityNodeInfoCompat) {
            cellBounds(virtualViewId, cellRect)
            cellRect.roundOut(boundsRect)
            node.setBoundsInParent(boundsRect)
            node.contentDescription = labelOf(virtualViewId).ifEmpty { " " }
            node.className = "android.widget.Button"
            val enabled = isEnabled && isEnabledCell(virtualViewId)
            val selected = isSelectedCell(virtualViewId)
            node.isEnabled = enabled
            node.isClickable = enabled
            node.isFocusable = true
            node.isSelected = selected
            if (enabled) node.addAction(AccessibilityNodeInfoCompat.ACTION_CLICK)
            val cols = if (mode == ViewMode.DAYS) 7 else 3
            node.setCollectionItemInfo(
                AccessibilityNodeInfoCompat.CollectionItemInfoCompat.obtain(
                    virtualViewId / cols, 1, virtualViewId % cols, 1, false, selected,
                ),
            )
        }

        override fun onPerformActionForVirtualView(virtualViewId: Int, action: Int, arguments: Bundle?): Boolean {
            if (action == AccessibilityNodeInfoCompat.ACTION_CLICK) {
                if (!isEnabled || !isEnabledCell(virtualViewId)) return false
                clickCell(virtualViewId)
                return true
            }
            return false
        }
    }

    /** For tests: the accessibility node provider that exposes the virtual cells. */
    internal val accessibilityHelper: ExploreByTouchHelper get() = touchHelper
}
