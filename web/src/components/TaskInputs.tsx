import { RadioGroup } from "../ui/RadioGroup";
import { codeSuggestions } from "../presentation/codeSuggestions";
import { TextInput, ChoiceControl } from "../ui/TextField";
import { MoneyField } from "../ui/MoneyField";
import { Select } from "../ui/Select";
import { grantFields, grantScope, grantTarget } from "../operation/grantTargetDraft";
import { affordanceSeed, type OperationAffordance } from "../operation/affordances";
import { usePresentation } from "../presentation/context";
import { renderCatalogKey } from "../presentation/messages";
import { isTerm, isVocabulary } from "../presentation/terms";
import { CatalogField } from "./CatalogField";
import { LookupInput } from "./LookupInput";
import { editGrantInput } from "../operation/operationDraft";
import { inputChoiceRestriction } from "../operation/inputChoices";
import { CorrectionInputs } from "./CorrectionInputs";
import { NoticeView } from "../presentation/Message";
import { productMetadata } from "../protocol/productMetadata";
import { taskInput, taskScalar } from "../protocol/taskCatalog";
import {
  relatedCaseDraft,
  isFormCollection,
  formValueText,
  type FormValues,
  type FormValue,
} from "../protocol/forms";
import type { CurrentCase } from "../protocol/types";
import type { Notice } from "../protocol/notices";
import type { OperationTaskDefinition, TaskInputId, OperationBinding } from "@contracts/client";

type Input = OperationTaskDefinition["inputs"][number];
type Props = {
  affordance?: OperationAffordance | undefined;
  task: OperationTaskDefinition;
  binding: OperationBinding;
  current: CurrentCase | null;
  values: FormValues;
  disabled: boolean;
  errors: Readonly<Record<string, Notice>>;
  constraintValues?: FormValues | undefined;
  onChange: (input: string, value: FormValue) => void;
  onFieldsChange: (values: FormValues, remove?: ReadonlyArray<string>) => void;
};
import { taskRowInputKey } from "../operation/taskIssues";
const caption = (p: ReturnType<typeof usePresentation>, id: TaskInputId, value: string): string => {
  const { vocabulary } = taskInput(id);
  if (vocabulary === null || !isVocabulary(vocabulary) || !isTerm(vocabulary, value)) {
    throw new Error("The declared choice has no Core presentation term.");
  }
  return p.term(vocabulary, value);
};
const choicesFor = (
  input: Input,
  affordance: OperationAffordance | undefined,
): ReadonlyArray<string> => {
  const narrowed: Readonly<Record<string, ReadonlyArray<string>>> | undefined = affordance?.choices;
  return narrowed?.[input.id] ?? input.choices;
};
const seed = (affordance: OperationAffordance | undefined, id: TaskInputId): string =>
  formValueText(affordanceSeed(affordance, id));
const ErrorText = ({ value, id }: { value: Notice | undefined; id?: string }) =>
  value === undefined ? null : (
    <p role="alert" id={id}>
      <NoticeView value={value} />
    </p>
  );
const helpIds = (hintId: string | null, error: Notice | undefined, key: string) =>
  [hintId === null ? null : `${key}-hint`, error === undefined ? null : `${key}-error`]
    .filter((id) => id !== null)
    .join(" ") || undefined;
const TaskInputHelp = ({
  metadata,
  error,
  control,
}: {
  metadata: { hintId: ReturnType<typeof taskInput>["hintId"] };
  error: Notice | undefined;
  control: string;
}) => {
  const p = usePresentation();
  return (
    <>
      {metadata.hintId === null ? null : (
        <p id={`${control}-hint`} className="field-description">
          {renderCatalogKey(p, metadata.hintId)}
        </p>
      )}
      <ErrorText value={error} id={`${control}-error`} />
    </>
  );
};
type InputProps = Props & { defaults: FormValues };
type ControlProps = InputProps & {
  input: Input;
  errorKey?: string;
  sharedErrorId?: string;
  required?: boolean;
};
const choiceHint = (input: Input, props: Props, offered: ReadonlyArray<string>, value: string) => {
  if (!offered.includes(value)) {
    return "ui.choiceNotOffered";
  }
  const restriction = inputChoiceRestriction(input, value, {
    ...props.constraintValues,
    ...grantFields(props.values),
  });
  return restriction === undefined ? null : (restriction.messageId ?? "ui.choiceNotOffered");
};
const ChoiceInput = ({ input, errorKey = input.id, ...props }: ControlProps) => {
  const p = usePresentation();
  const metadata = taskInput(input.id);
  const label = renderCatalogKey(p, metadata.labelId);
  const error = props.errors[errorKey];
  const offered = choicesFor(input, props.affordance);
  const selected = formValueText(
    Object.hasOwn(props.values, input.id) ? props.values[input.id] : props.defaults[input.id],
  );
  const options =
    offered.includes(selected) || !input.choices.some((value) => value === selected)
      ? offered
      : [...offered, selected];
  const optional = input.mode === "OPTIONAL";
  const radioOptions = options.map((value) => {
    const hint = choiceHint(input, props, offered, value);
    return {
      value,
      label: caption(p, input.id, value),
      unavailable: hint === null ? undefined : renderCatalogKey(p, hint),
    };
  });
  return (
    <RadioGroup
      id={`field-${errorKey}`}
      name={errorKey}
      label={label}
      disabled={props.disabled}
      invalid={error !== undefined}
      describedBy={helpIds(metadata.hintId, error, errorKey)}
      value={selected}
      options={
        optional
          ? [{ value: "", label: p.text("ui.leaveUnchanged") }, ...radioOptions]
          : radioOptions
      }
      onChange={(value) => {
        if (metadata.kind === "GROUP" && value === "") {
          props.onFieldsChange({}, [input.id]);
        } else {
          props.onChange(input.id, value);
        }
      }}
    >
      <TaskInputHelp metadata={metadata} error={error} control={errorKey} />
    </RadioGroup>
  );
};
const isPeopleReference = (task: Props["task"], input: Input) =>
  task.subject === "PEOPLE" && input.id === "field:caseReference";

const InputControl = ({
  input,
  errorKey = input.id,
  sharedErrorId,
  required,
  ...props
}: ControlProps) => {
  const p = usePresentation();
  const peopleReference = isPeopleReference(props.task, input);
  const metadata = peopleReference ? { ...taskInput(input.id), hintId: null } : taskInput(input.id);
  const label = renderCatalogKey(p, metadata.labelId);
  const error = props.errors[errorKey];
  if (input.choices.length > 0) {
    return <ChoiceInput input={input} errorKey={errorKey} {...props} />;
  }
  const value = formValueText(props.values[input.id]);
  const optional = input.mode === "OPTIONAL" && required !== true;
  const common = {
    optional,
    inputName: errorKey,
    value,
    disabled: props.disabled,
    error,
    sharedErrorId,
    onChange: (next: string) => {
      if (props.task.creates && optional && next === "") {
        props.onFieldsChange({}, [input.id]);
      } else {
        props.onChange(input.id, next);
      }
    },
  };
  if (input.choicesFrom !== null && props.current !== null) {
    return (
      <LookupInput
        {...common}
        metadata={metadata}
        caseId={props.current.subject.caseId}
        lookup={input.choicesFrom}
        {...(input.retainedChoiceLabel === null
          ? {}
          : {
              retainedChoice: {
                value: seed(props.affordance, input.id),
                labelId: input.retainedChoiceLabel,
              },
            })}
      />
    );
  }
  const field = taskScalar(input.id);
  if (field !== undefined) {
    return (
      <CatalogField
        {...common}
        field={field}
        {...(peopleReference ? { description: p.text("label.existingCaseSelectionHint") } : {})}
      />
    );
  }
  return (
    <div className="text-field">
      <label className="field-label-row" htmlFor={errorKey}>
        {label}
      </label>
      <TextInput
        id={errorKey}
        name={errorKey}
        type="text"
        autoComplete="off"
        dir="auto"
        value={formValueText(props.values[input.id])}
        disabled={props.disabled}
        aria-invalid={error !== undefined || undefined}
        aria-describedby={helpIds(metadata.hintId, error, errorKey)}
        onChange={(event) => {
          props.onChange(input.id, event.target.value);
        }}
      />
      <TaskInputHelp metadata={metadata} error={error} control={errorKey} />
    </div>
  );
};
const catalogField = (input: Input) =>
  productMetadata.catalog.fields.find((field) => field.name === taskInput(input.id).key);

const PairedInputs = ({ input, peer, ...props }: InputProps & { input: Input; peer: Input }) => {
  const p = usePresentation();
  const amountField = catalogField(input);
  const currencyField = catalogField(peer);
  if (amountField === undefined || currencyField === undefined) {
    throw new Error("Money fields require both catalog members.");
  }
  const amountError = props.errors[input.id];
  const currencyError = props.errors[peer.id];
  const currencies = codeSuggestions(p.language === "en-XA" ? "en" : p.language, true);
  const label = renderCatalogKey(p, taskInput(input.id).labelId);
  const currencyLabel = renderCatalogKey(p, taskInput(peer.id).labelId);
  const optional = props.task.creates && input.mode === "OPTIONAL" && peer.mode === "OPTIONAL";
  const change = (id: TaskInputId, value: string) => {
    if (optional && value === "") {
      props.onFieldsChange({}, [id]);
    } else {
      props.onChange(id, value);
    }
  };
  return (
    <MoneyField
      label={label}
      groupLabel={p.text("ui.pairedFacts", { first: label, second: currencyLabel })}
      optional={optional ? p.text("label.optional") : null}
      presence={p.text(optional ? "label.moneyPairOptional" : "label.moneyPairTogether")}
      hint={p.hint(amountField)}
      rule={{ name: amountField.name, id: amountField.ruleId }}
      disabled={props.disabled}
      amount={{
        id: input.id,
        fieldName: amountField.name,
        value: formValueText(props.values[input.id]),
        onChange: (value) => {
          change(input.id, value);
        },
      }}
      currency={{
        id: peer.id,
        label: currencyLabel,
        hint: p.hint(currencyField),
        value: formValueText(props.values[peer.id]),
        fieldName: currencyField.name,
        options: currencies.map((currency) => ({ id: currency.code, label: currency.code })),
        onChange: (value) => {
          change(peer.id, value);
        },
      }}
      {...(amountError === undefined && currencyError === undefined
        ? {}
        : {
            error: (
              <>
                <ErrorText value={amountError} />
                <ErrorText value={currencyError} />
              </>
            ),
          })}
    />
  );
};

const SelectedValue = ({ input, peer, ...props }: InputProps & { input: Input; peer?: Input }) => {
  const p = usePresentation();
  const members = peer === undefined ? [input] : [input, peer];
  const ids = members.map((member) => member.id);
  const selected = ids.some((id) => Object.hasOwn(props.values, id));
  const first = renderCatalogKey(p, taskInput(input.id).labelId);
  const title =
    peer === undefined
      ? first
      : p.text("ui.pairedFacts", {
          first,
          second: renderCatalogKey(p, taskInput(peer.id).labelId),
        });
  const clear = input.clearable;
  let control = null;
  if (selected && (!clear || props.values[input.id] !== null)) {
    control =
      peer === undefined ? (
        <InputControl input={input} {...props} />
      ) : (
        <PairedInputs input={input} peer={peer} {...props} />
      );
  }
  return (
    <fieldset className="selected-fact">
      <legend>
        <label>
          <ChoiceControl
            type="checkbox"
            disabled={props.disabled}
            checked={selected}
            data-selects-fields={members.map((member) => taskInput(member.id).key).join(" ")}
            onChange={(event) => {
              props.onFieldsChange(
                event.target.checked
                  ? Object.fromEntries(
                      members.map((member) => [member.id, seed(props.affordance, member.id)]),
                    )
                  : {},
                event.target.checked ? [] : ids,
              );
            }}
          />
          {p.text(input.mode === "OPTIONAL" ? "ui.recordOptionalFact" : "ui.changeFact", {
            field: title,
          })}
        </label>
      </legend>
      {selected && clear ? (
        <label>
          <ChoiceControl
            type="checkbox"
            disabled={props.disabled}
            checked={props.values[input.id] === null}
            onChange={(event) => {
              props.onChange(
                input.id,
                event.target.checked ? null : seed(props.affordance, input.id),
              );
            }}
          />
          {p.text("correction.CLEAR.label")}
        </label>
      ) : null}
      {control}
    </fieldset>
  );
};
const permitted = (input: Input, props: Props): boolean => {
  const editable =
    props.affordance === undefined ? undefined : new Set<string>(props.affordance.editable);
  const authored = input.source === "AUTHORED";
  const scoped =
    input.id !== "field:caseReference" ||
    props.task.subject !== "PEOPLE" ||
    grantScope(props.values) === "CASE";
  return authored && (editable === undefined || editable.has(input.id)) && scoped;
};
const selectsValue = (input: Input, subject: Props["task"]["subject"]): boolean => {
  // The grant scope already controls omission; a visible case reference is required.
  if (subject === "PEOPLE" && input.id === "field:caseReference") {
    return false;
  }
  return (
    input.mode === "UPDATE" ||
    (input.mode === "OPTIONAL" &&
      (taskInput(input.id).kind === "FIELD" || input.id === "input:profile.contact"))
  );
};
const selectsField = (input: Input, task: Props["task"]) =>
  !task.creates && selectsValue(input, task.subject);

const maySelectGrantTarget = (editable: ReadonlyArray<string> | undefined) =>
  editable === undefined ||
  editable.includes("input:caseId") ||
  editable.includes("field:caseReference");
const GrantTargetInput = ({
  inputs,
  errorKey,
  editableTarget,
  ...props
}: InputProps & {
  inputs: ReadonlyArray<Input>;
  errorKey?: (id: TaskInputId) => string;
  editableTarget?: ReadonlyArray<string>;
}) => {
  const p = usePresentation();
  const raw = grantTarget(props.values);
  const scope = inputs.find((input) => input.id === "input:scope");
  const selected = raw.selection;
  const active = inputs.find(
    (input) => input.id === (selected.kind === "ID" ? "input:caseId" : "field:caseReference"),
  );
  const editable: ReadonlyArray<string> | undefined = editableTarget ?? props.affordance?.editable;
  const maySelect = maySelectGrantTarget(editable);
  const disabled = (id: TaskInputId) =>
    props.disabled || (editable !== undefined && !editable.includes(id));
  const key = (id: TaskInputId) => errorKey?.(id) ?? id;
  const set = (selection: typeof raw.selection) => {
    props.onChange("input:scope", { kind: "GRANT_TARGET", selection });
  };
  const fields = grantFields({ ...props.values, "input:scope": raw });
  return (
    <>
      {scope === undefined ? null : (
        <InputControl
          {...props}
          input={scope}
          disabled={disabled(scope.id)}
          values={fields}
          errorKey={key(scope.id)}
          onChange={(_id, value) => {
            set(
              value === "INSTALLATION" ? { kind: "INSTALLATION" } : { kind: "REFERENCE", text: "" },
            );
          }}
        />
      )}
      {"text" in selected ? (
        <>
          {maySelect ? (
            <Select
              label={p.text("label.caseSelection")}
              value={selected.kind}
              disabled={props.disabled}
              options={[
                { value: "REFERENCE", label: p.fieldLabel("caseReference") },
                { value: "ID", label: p.fieldLabel("caseId") },
              ]}
              onChange={(value) => {
                set({ kind: value === "ID" ? "ID" : "REFERENCE", text: "" });
              }}
            />
          ) : null}
          {active === undefined ? null : (
            <InputControl
              {...props}
              input={active}
              required
              disabled={disabled(active.id)}
              values={fields}
              errorKey={key(active.id)}
              onChange={(_id, value) => {
                set({ kind: selected.kind, text: formValueText(value) });
              }}
            />
          )}
        </>
      ) : null}
    </>
  );
};
const RelatedCaseInput = ({ input, ...props }: InputProps & { input: Input }) => {
  const p = usePresentation();
  const draft = relatedCaseDraft(props.values[input.id]);
  const error = props.errors[input.id];
  const label =
    draft.mode === "ID" ? "field.relatedCaseId.label" : "field.relatedCaseReference.label";
  return (
    <div className="task-field-wide">
      <Select
        label={p.text("label.caseSelection")}
        value={draft.mode}
        disabled={props.disabled}
        options={[
          { value: "REFERENCE", label: p.text("field.relatedCaseReference.label") },
          { value: "ID", label: p.text("field.relatedCaseId.label") },
        ]}
        onChange={(value) => {
          props.onChange(input.id, {
            kind: "RELATED_CASE",
            mode: value === "ID" ? "ID" : "REFERENCE",
            text: "",
          });
        }}
      />
      <label className="field-label-row" htmlFor={input.id}>
        {p.text(label)}
      </label>
      <TextInput
        id={input.id}
        name={input.id}
        type="text"
        autoComplete="off"
        dir="ltr"
        value={draft.text}
        disabled={props.disabled}
        aria-required="true"
        aria-invalid={error !== undefined || undefined}
        aria-describedby={helpIds(null, error, input.id)}
        onChange={(event) => {
          props.onChange(input.id, { ...draft, text: event.target.value });
        }}
      />
      <TaskInputHelp metadata={taskInput(input.id)} error={error} control={input.id} />
    </div>
  );
};

const isGrantInput = (input: Input) =>
  ["input:scope", "input:caseId", "field:caseReference"].includes(input.id);

const Fields = ({
  inputs,
  showSections = false,
  ...props
}: InputProps & { inputs: ReadonlyArray<Input>; showSections?: boolean }) => {
  const p = usePresentation();
  const render = (input: Input) => {
    if (input.id === "input:relatedCase") {
      return <RelatedCaseInput key={input.id} input={input} {...props} />;
    }
    if (inputs.some((owner) => owner.pairedWith === input.id)) {
      return null;
    }
    const peer = inputs.find((candidate) => candidate.id === input.pairedWith);
    if (selectsField(input, props.task)) {
      return (
        <div key={input.id} className="task-field-wide">
          <SelectedValue input={input} {...(peer === undefined ? {} : { peer })} {...props} />
        </div>
      );
    }
    if (peer !== undefined) {
      return (
        <div key={input.id}>
          <PairedInputs input={input} peer={peer} {...props} />
        </div>
      );
    }
    const scalar = taskScalar(input.id)?.scalar;
    const narrative = scalar?.kind === "PLAIN_TEXT" && scalar.allowsLineFeed;
    const wide = input.choices.length > 0 || narrative;
    return (
      <div key={input.id} className={wide ? "task-field-wide" : undefined}>
        <InputControl input={input} {...props} />
      </div>
    );
  };
  const hasGrantTarget =
    props.task.subject === "PEOPLE" &&
    props.task.inputs.some((input) => input.id === "input:scope") &&
    inputs.some(isGrantInput);
  const sections = new Map<NonNullable<ReturnType<typeof catalogField>>["section"], Input[]>();
  for (const input of inputs) {
    if (hasGrantTarget && isGrantInput(input)) {
      continue;
    }
    const section = showSections ? (catalogField(input)?.section ?? null) : null;
    const fields = sections.get(section);
    if (fields === undefined) {
      sections.set(section, [input]);
    } else {
      fields.push(input);
    }
  }
  return (
    <>
      {hasGrantTarget && <GrantTargetInput {...props} inputs={props.task.inputs} />}
      {[...sections].map(([section, fields]) =>
        section === null ? (
          <div className="task-field-grid" key="ungrouped">
            {fields.map(render)}
          </div>
        ) : (
          <section className="task-field-section" key={section}>
            <h3>{p.term("section", section)}</h3>
            <div className="task-field-grid">{fields.map(render)}</div>
          </section>
        ),
      )}
    </>
  );
};
const CollectionRows = ({
  collection,
  ...props
}: InputProps & { collection: OperationTaskDefinition["collections"][number] }) => {
  const p = usePresentation();
  const value = props.values[collection.id];
  const rows = isFormCollection(value) ? value.rows : [];
  const hasGrantTarget = collection.inputs.some(isGrantInput);
  const update = (next: typeof rows) => {
    props.onChange(collection.id, { kind: "COLLECTION", rows: next });
  };
  return (
    <section
      className="task-collection"
      id={`field-${collection.id}`}
      aria-labelledby={`label-${collection.id}`}
    >
      <h3 id={`label-${collection.id}`}>{renderCatalogKey(p, collection.labelId)}</h3>
      {rows.map((row, index) => (
        <fieldset key={row.key} disabled={props.disabled} className="collection-item">
          <legend>{p.text(collection.itemLabelId, { number: p.integer(index + 1) })}</legend>
          {hasGrantTarget && (
            <GrantTargetInput
              {...props}
              defaults={collection.defaults}
              inputs={collection.inputs}
              editableTarget={collection.inputs.map((input) => input.id)}
              values={row.values}
              current={null}
              errorKey={(id) => taskRowInputKey(collection.id, row.key, id)}
              onChange={(id, nextValue) => {
                update(
                  rows.map((previous) =>
                    previous.key === row.key
                      ? { ...previous, values: editGrantInput(previous.values, id, nextValue) }
                      : previous,
                  ),
                );
              }}
            />
          )}
          {collection.inputs
            .filter((input) => !hasGrantTarget || !isGrantInput(input))
            .map((input) => (
              <InputControl
                key={input.id}
                {...props}
                input={input}
                defaults={collection.defaults}
                current={null}
                constraintValues={props.values}
                values={row.values}
                errorKey={taskRowInputKey(collection.id, row.key, input.id)}
                onChange={(id, nextValue) => {
                  update(
                    rows.map((previous) =>
                      previous.key === row.key
                        ? { ...previous, values: editGrantInput(previous.values, id, nextValue) }
                        : previous,
                    ),
                  );
                }}
              />
            ))}
          <button
            type="button"
            disabled={props.disabled || rows.length <= collection.minimumRows}
            onClick={() => {
              update(rows.filter((previous) => previous.key !== row.key));
            }}
          >
            {renderCatalogKey(p, collection.removeLabelId)}
          </button>
        </fieldset>
      ))}
      <ErrorText value={props.errors[collection.id] ?? props.errors[collection.input]} />
      <button
        type="button"
        disabled={props.disabled || rows.length >= collection.maximumRows}
        onClick={() => {
          update([
            ...rows,
            {
              key: crypto.randomUUID(),
              values: { ...collection.defaults },
            },
          ]);
        }}
      >
        {renderCatalogKey(p, collection.addLabelId)}
      </button>
    </section>
  );
};
export const TaskInputs = (props: Props) => {
  const inputProps = { ...props, defaults: props.task.defaults };
  const visible = props.task.inputs.filter((input) => permitted(input, props));
  const selectors = visible.filter((input) => taskInput(input.id).kind === "GROUP");
  const sectionName = (input: Input) => taskInput(input.id).group;
  const currentGroups = props.current?.screen.currentGroups ?? [];
  const grouped = visible.filter(
    (input) =>
      input.mode === "UPDATE" && currentGroups.some((group) => group.group === sectionName(input)),
  );
  const groups = new Set([...selectors, ...grouped].map(sectionName));
  const ordinary = visible.filter((input) => !groups.has(sectionName(input)));
  return (
    <>
      <Fields inputs={ordinary} showSections {...inputProps} />
      {[...groups].map((group) => {
        const selector = selectors.find((input) => sectionName(input) === group);
        const fields = visible.filter(
          (input) => taskInput(input.id).kind === "FIELD" && sectionName(input) === group,
        );
        return (
          <section className="correction-group" key={group}>
            {selector === undefined ? null : <InputControl input={selector} {...inputProps} />}
            {fields.length === 0 ? null : (
              <CorrectionInputs group={group} current={props.current}>
                <Fields inputs={fields} {...inputProps} />
              </CorrectionInputs>
            )}
          </section>
        );
      })}
      {props.task.collections.map((collection) => (
        <CollectionRows key={collection.id} collection={collection} {...inputProps} />
      ))}
    </>
  );
};
