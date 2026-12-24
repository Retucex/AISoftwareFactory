namespace Factory.Tests;

/// <summary>
/// A stand-in for `backlog` that keeps a board: it creates, edits, archives, shows and lists tasks and decisions with the
/// options and the JSON of the real one, and writes the task and decision files the factory reads. An item's
/// fields are in backlog/.items/&lt;id&gt;/, escaped for JSON.
/// FACTORY_TEST_BACKLOG names the real program to run the same tests with instead.
/// </summary>
static class BacklogStub
{
    public static string Script => Environment.GetEnvironmentVariable("FACTORY_TEST_BACKLOG") is { Length: > 0 } real ? $"exec '{real}' \"$@\"" : Fake;

    const string Fake = """
        esc() { printf '%s\n' "$1" | sed -e 's/\\/\\\\/g' -e 's/"/\\"/g' | awk 'NR>1{printf "\\n"} {printf "%s",$0}'; }
        put() { esc "$2" > "$I/$1"; }
        add() { esc "$2" >> "$I/$1"; echo >> "$I/$1"; }
        each() { old=$IFS; IFS=,; for v in $2; do add "$1" "$v"; done; IFS=$old; }
        # The line of a list of checks, from 1, is checked.
        check() { awk -v n="$2" 'NR==n{sub(/^false/,"true")} {print}' "$I/$1" > "$I/new"; mv "$I/new" "$I/$1"; }
        str() { if [ -s "$I/$2" ]; then printf ',"%s":"%s"' "$1" "$(cat "$I/$2")"; else printf ',"%s":null' "$1"; fi; }
        arr() { printf ',"%s":[' "$1"; [ -f "$I/$1" ] && awk '{printf "%s\"%s\"", (NR>1?",":""), $0}' "$I/$1"; printf ']'; }
        checks() { printf ',"%s":[' "$1"; [ -f "$I/$1" ] && awk '{c=$1; sub(/^[a-z]* /,""); printf "%s{\"index\":%d,\"text\":\"%s\",\"checked\":%s}", (NR>1?",":""), NR, $0, c}' "$I/$1"; printf ']'; }
        yaml() { printf '%s:\n' "$1"; [ -f "$I/$2" ] && awk '{printf "  - \"%s\"\n", $0}' "$I/$2"; }
        count() { if [ -f "$I/$1" ]; then awk 'END{print NR}' "$I/$1"; else echo 0; fi; }
        slug() { sed -e 's/[^A-Za-z0-9][^A-Za-z0-9]*/-/g' -e 's/^-//' -e 's/-$//' "$I/title"; }
        section() { [ -f "$I/$2.raw" ] || [ "$2" != ALTERNATIVES ] || return 0
          printf '## %s\n\n<!-- SECTION:%s:BEGIN -->\n' "$1" "$2"; [ -s "$I/$2.raw" ] && cat "$I/$2.raw"; printf '<!-- SECTION:%s:END -->\n\n' "$2"; }
        body() { section Context CONTEXT; section Decision DECISION; section Consequences CONSEQUENCES; section Alternatives ALTERNATIVES; }
        low() { printf '%s' "$1" | tr A-Z a-z; }
        need() { [ -d "backlog/.items/$id" ] || { echo "$id not found" >&2; exit 1; }; }
        next() { n=1; while [ -d "backlog/.items/$1$n" ]; do n=$((n+1)); done; printf '%s%s' "$1" "$n"; }

        if [ "$1" = init ]; then
          mkdir -p backlog/tasks backlog/decisions backlog/.items; p=task
          for a; do [ "$last" = --task-prefix ] && p=$a; last=$a; done
          printf 'default_status: "To Do"\nstatuses: ["To Do", "In Progress", "Done"]\nlabels: []\nauto_commit: false\ntask_prefix: "%s"\n' "$p" > backlog/config.yml; exit 0
        fi
        if [ "$1" = --version ]; then echo 0; exit 0; fi
        kind=$1; verb=$2; shift 2
        case "$kind $verb" in
          "config get") sed -n "s/^$1: //p" backlog/config.yml | tr -d '[]"'; exit 0 ;;
          "task list"|"decision list")
            printf '{"%ss":[' "$kind"; sep=
            for I in backlog/.items/*/; do
              I=${I%/}; id=${I##*/}; [ -f "$I/kind.$kind" ] && [ ! -f "$I/archived" ] || continue
              printf '%s{"id":"%s","acceptanceCriteriaCount":%s' "$sep" "$id" "$(count acceptanceCriteria)"; sep=,
              str title title; str status status; arr labels; arr references; arr dependencies; printf '}'
            done
            echo ']}'; exit 0 ;;
          "task view"|"decision view")
            id=$1; need; I=backlog/.items/$id; printf '{"%s":{"id":"%s"' "$kind" "$id"
            for k in title status priority type project dueDate milestone parentTaskId supersededBy description implementationPlan implementationNotes finalSummary; do str $k $k; done
            for k in assignees labels dependencies references documentation modifiedFiles; do arr $k; done
            checks acceptanceCriteria; checks definitionOfDone
            printf ',"comments":['; [ -f "$I/comments" ] && awk -F'	' '{printf "%s{\"author\":%s,\"body\":\"%s\"}", (NR>1?",":""), ($1==""?"null":"\"" $1 "\""), $2}' "$I/comments"; printf ']'
            [ "$kind" = decision ] && printf ',"content":"%s"' "$(esc "$(body)")"
            echo '}}'; exit 0 ;;
          "task create"|"decision create")
            parent=; prev=; for a; do [ "$prev" = -p ] && parent=$a; prev=$a; done
            if [ "$kind" = decision ]; then id=$(next decision-)
            elif [ -n "$parent" ]; then id=$(next "$parent.")
            else id=$(next "$(sed -n 's/^task_prefix: "\(.*\)"/\1/p' backlog/config.yml | tr a-z A-Z)-"); fi
            I=backlog/.items/$id; mkdir -p "$I"; : > "$I/kind.$kind"
            [ "$kind" = task ] && put status "To Do"
            echo "$(ls backlog/.items | wc -l | tr -d ' ')000" > "$I/ordinal" ;;
          "task archive"|"decision archive")
            id=$1; need; I=backlog/.items/$id; [ -f "$I/archived" ] && { echo "$kind $id is archived" >&2; exit 1; }
            : > "$I/archived"; mkdir -p "backlog/archive/${kind}s"; mv "backlog/${kind}s/$(low "$id") - "* "backlog/archive/${kind}s/"
            echo "Archived $kind $id"; exit 0 ;;
          "task edit"|"decision edit") id=$1; shift; need; I=backlog/.items/$id; [ -f "$I/archived" ] && { echo "$id is archived" >&2; exit 1; } ;;
          *) echo "no $kind $verb" >&2; exit 1 ;;
        esac
        author=; comment=
        while [ $# -gt 0 ]; do
          case "$1" in
            --no-dod-defaults) shift; continue ;;
            --) shift; put title "$1" ;;
            -t) put title "$2" ;;
            -s) put status "$2" ;;
            -d) put description "$2" ;;
            -a) each assignees "$2" ;;
            -l) each labels "$2" ;;
            -p) put parentTaskId "$2" ;;
            --priority) case "$2" in high|medium|low) put priority "$2" ;; *) echo "Invalid priority: $2" >&2; exit 1 ;; esac ;;
            --type) put type "$2" ;;
            --project) echo 'No projects are configured.' >&2; exit 1 ;;
            --due-date) put dueDate "$2" ;;
            --superseded-by) put supersededBy "$2" ;;
            --plan) put implementationPlan "$2" ;;
            --notes) put implementationNotes "$2" ;;
            --final-summary) put finalSummary "$2" ;;
            --ac) add acceptanceCriteria "false $2" ;;
            --dod) add definitionOfDone "false $2" ;;
            --check-ac) check acceptanceCriteria "$2" ;;
            --check-dod) check definitionOfDone "$2" ;;
            --dep) rm -f "$I/dependencies"; each dependencies "$2" ;;
            --ref) each references "$2" ;;
            --doc) each documentation "$2" ;;
            --add-ref) add references "$2" ;;
            --add-doc) add documentation "$2" ;;
            --remove-ref) grep -vxF -- "$2" "$I/references" > "$I/new"; mv "$I/new" "$I/references" ;;
            --remove-doc) grep -vxF -- "$2" "$I/documentation" > "$I/new"; mv "$I/new" "$I/documentation" ;;
            --modified-file) each modifiedFiles "$2" ;;
            --comment) comment=$2 ;;
            --comment-author) author=$2 ;;
            --context|--decision|--consequences|--alternatives) printf '%s\n' "$2" > "$I/$(printf '%s' "${1#--}" | tr a-z A-Z).raw" ;;
            *) echo "unknown option $1" >&2; exit 1 ;;
          esac
          shift; [ $# -gt 0 ] && shift
        done
        [ -n "$comment" ] && printf '%s\t%s\n' "$(esc "$author")" "$(esc "$comment")" >> "$I/comments"
        mkdir -p "backlog/${kind}s"; rm -f "backlog/${kind}s/$(low "$id") - "*
        {
          printf -- '---\nid: %s\ntitle: "%s"\nstatus: %s\n' "$id" "$(cat "$I/title")" "$(cat "$I/status")"
          if [ "$kind" = task ]; then
            yaml labels labels; yaml dependencies dependencies; yaml documentation documentation; printf 'ordinal: %s\n---\n\n<!-- AC:BEGIN -->\n' "$(cat "$I/ordinal")"
            [ -f "$I/acceptanceCriteria" ] && sed -e 's/^false/- [ ]/' -e 's/^true/- [x]/' "$I/acceptanceCriteria"
            printf '<!-- AC:END -->\n'
          else printf -- '---\n'; body; fi
        } > "backlog/${kind}s/$(low "$id") - $(slug).md"
        case $verb in create) echo "Created $kind $id" ;; *) echo "Updated $kind $id" ;; esac
        """;
}
