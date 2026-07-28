import sys
import os


def pretty_format_json_text(text: str, indent_size: int = 2) -> str:
    result = []
    indent = 0
    in_string = False
    escape = False

    for char in text:
        if in_string:
            result.append(char)

            if escape:
                escape = False
            elif char == "\\":
                escape = True
            elif char == '"':
                in_string = False

            continue

        if char == '"':
            in_string = True
            result.append(char)

        elif char in "{[":
            result.append(char)
            indent += 1
            result.append("\n")
            result.append(" " * (indent * indent_size))

        elif char in "}]":
            indent -= 1
            result.append("\n")
            result.append(" " * (indent * indent_size))
            result.append(char)

        elif char == ",":
            result.append(char)
            result.append("\n")
            result.append(" " * (indent * indent_size))

        elif char == ":":
            result.append(": ")

        elif char in " \t\r\n":
            continue

        else:
            result.append(char)

    return "".join(result)


def make_output_path(input_path: str) -> str:
    folder = os.path.dirname(input_path)
    filename = os.path.basename(input_path)

    name, ext = os.path.splitext(filename)

    return os.path.join(
        folder,
        name + "_pretty" + ext
    )


def main():
    if len(sys.argv) < 2:
        print("Usage:")
        print("  python Script/json_preserve.py input.json")
        print("  python Script/json_preserve.py input.json output.json")
        sys.exit(1)

    input_path = sys.argv[1]

    if len(sys.argv) >= 3:
        output_path = sys.argv[2]
    else:
        output_path = make_output_path(input_path)

    if not os.path.exists(input_path):
        print("Input file not found:", input_path)
        sys.exit(1)

    with open(input_path, "r", encoding="utf-8") as f:
        text = f.read()

    pretty_text = pretty_format_json_text(text, indent_size=2)

    with open(output_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(pretty_text)

    print("Formatted JSON saved:")
    print(output_path)


if __name__ == "__main__":
    main()