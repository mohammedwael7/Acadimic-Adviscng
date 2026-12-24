import { useState } from "react";
import { Actions, Alert, Button } from "../ui";
import { applyDisplay, readDisplay, saveDisplay } from "./display";

const GROUPS = [
  { key: "theme", label: "نمط المظهر", options: [["light", "فاتح"], ["dark", "داكن"]] },
  { key: "font", label: "حجم الخط", options: [["small", "صغير"], ["medium", "متوسط"], ["large", "كبير"]] },
  { key: "density", label: "كثافة عرض الجداول", options: [["comfortable", "مريح"], ["compact", "مضغوط"]] },
];

/** The choices show at once; leaving without saving brings back the saved ones. */
function DisplayPreferences({ greeting }) {
  const [saved, setSaved] = useState(readDisplay);
  const [display, setDisplay] = useState(saved);
  const [isSaved, setIsSaved] = useState(false);
  const isChanged = GROUPS.some(({ key }) => display[key] !== saved[key]);

  const choose = (key, value) => {
    const next = { ...display, [key]: value };
    setDisplay(next);
    applyDisplay(next);
    setIsSaved(false);
  };
  const save = () => {
    saveDisplay(display);
    setSaved(display);
    setIsSaved(true);
  };
  const undo = () => {
    setDisplay(saved);
    applyDisplay(saved);
  };

  return (
    <div className="stack">
      <div className="display-preview">
        <small className="muted">معاينة العرض</small>
        <p>
          <strong>{greeting}</strong>
        </p>
      </div>
      {GROUPS.map(({ key, label, options }) => (
        <fieldset key={key} className="choice-group">
          <legend>{label}</legend>
          {options.map(([value, text]) => (
            <label key={value}>
              <input
                type="radio"
                name={key}
                value={value}
                checked={display[key] === value}
                onChange={() => choose(key, value)}
              />
              {text}
            </label>
          ))}
        </fieldset>
      ))}
      <p className="muted">تظهر اختياراتك فورًا في المعاينة، وتُحفظ على هذا المتصفح.</p>
      {isSaved && <Alert type="success" title="تم حفظ إعدادات العرض" />}
      <Actions>
        <Button disabled={!isChanged} onClick={undo}>
          تراجع
        </Button>
        <Button variant="accent" disabled={!isChanged} onClick={save}>
          حفظ التفضيلات
        </Button>
      </Actions>
    </div>
  );
}

export default DisplayPreferences;
