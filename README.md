# קואליציה עיוורת

משחק: מרכיבים קואליציה של 61 מנדטים לפי ציטוטים אמיתיים של ראשי המפלגות, בלי לדעת מי אמר.

- `index.html` — המשחק כולו
- `og.png` — תמונת התצוגה לשיתוף
- `schema.sql` — הגדרת מסד הנתונים ב־Supabase

## שמות לרכבים (`cars/`)

הצבעה משותפת על שמות לרכבים: https://voody1995.github.io/koalitsia/cars/

- `cars/index.html` — האפליקציה
- `cars/schema.sql` — מסד הנתונים (סכמה `car_names` באותו Supabase)
- `cars/SETUP.md` — הוראות הקמה (Supabase + Google)

## נוכחות מחלקה (`attendance/`)

מעקב נוכחות חיילים בסבב, לפי שעות: https://voody1995.github.io/koalitsia/attendance/

- `attendance/index.html` — האפליקציה (קובץ יחיד, בלי שרת)
- הנתונים נשמרים רק ב־localStorage של הדפדפן. אין שמות או לוחות זמנים בריפו.
- ייבוא מהגיליון: הגדרות ← בחירת קובץ CSV של הלשונית "קו זיקים".
