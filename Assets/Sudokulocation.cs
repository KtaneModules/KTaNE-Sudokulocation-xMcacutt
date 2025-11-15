using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DefaultNamespace;
using KModkit;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

public class RegularSudokuData
{
    public List<int> solution { get; set; } = new List<int>();
}

public class Sudokulocation : Module
{
    public VisualizerPanel debugPanel;
    public int size = 4;
    public TextAsset grids4x4;
    public TextAsset grids9x9;
    public RegularSudokuData sudokuData;
    public string[] directions;
    public Vector2Int position;
    public System.Random random = new System.Random();
    private List<int> playerGrid;
    public KMSelectable upButton;
    public KMSelectable rightButton;
    public KMSelectable downButton;
    public KMSelectable leftButton;
    public MeshRenderer[] segments;
    public Material segmentOnMat;
    public Material segmentOffMat;
    public Transform baseTransform;
    public Vector3 forwardTarget;
    public Vector3 backwardTarget;
    public float moveSpeed = 0.0001f;
    private Coroutine currentMoveCoroutine;
    public KMSelectable submitButton;
    public KMSelectable[] segmentButtons; 
    private bool[] currentSegmentState = new bool[7];
    private SudokulocationSettings settings;
    
    string Encode(int r, int c) => $"{(char)('A' + c)}{r + 1}";
    
    protected override void ModuleStart()
    {
        base.ModuleStart();
        var modConfig = new ModConfig<SudokulocationSettings>("Sudokulocation");
        settings = modConfig.Read();
        modConfig.Write(settings);
        size = settings.extremeMode ? 9 : 4;
        switch (size)
        {
            case 9:
                sudokuData = JsonConvert.DeserializeObject<RegularSudokuData[]>(grids9x9.text).PickRandom();
                break;
            case 4:
                sudokuData = JsonConvert.DeserializeObject<RegularSudokuData[]>(grids4x4.text).PickRandom();
                break;
            default:
                throw new Exception("Invalid size specified...");
        }
        
        
        if (sudokuData?.solution == null || sudokuData.solution.Count == 0)
            throw new Exception("Sudoku data failed to load properly — check your JSON assignments.");
        
        playerGrid = new List<int>(sudokuData.solution);
        
        directions = new string[size * size]; 
        var index = random.Next(0, size * size);
        var row = index / size;
        var col = index % size;
        var surrounding = new[]
        {
            sudokuData.solution[index],
            sudokuData.solution[(row - 1 + size) % size * size + col],
            sudokuData.solution[(row + size) % size * size + col],
            sudokuData.solution[row * size + (col - 1 + size) % size],
            sudokuData.solution[row * size + (col + 1) % size]
        };
        var newValue = Enumerable.Range(1, size)
            .Where(v => size > 4 ? !surrounding.Contains(v) : sudokuData.solution[index] != v)
            .OrderBy(_ => random.Next())
            .First();
        playerGrid[index] = newValue;
        
        for (var i = 0; i < size * size; i++) { directions[i] = new string("URDL".ToCharArray().Shuffle()); }
        
        position = new Vector2Int(random.Next(0, size), random.Next(0, size));
        SetSegments(playerGrid[position.y * size + position.x]);

        if (settings.showVisualizer)
        {
            debugPanel.gameObject.SetActive(true);
            debugPanel.Initialize(size, playerGrid.ToArray());
            debugPanel.UpdateArrowPosition(position.y, position.x);
        }
        else
            debugPanel.gameObject.SetActive(false);

        "Original grid:".Log(this);
        Enumerable.Range(0, size)
            .Select(i => sudokuData.solution.Skip(i * size).Take(size).Join(" "))
            .ToList()
            .ForEach(r => r.Log(this));
        
        "Grid with changed cell:".Log(this);
        Enumerable.Range(0, size)
            .Select(i => playerGrid.Skip(i * size).Take(size).Join(" "))
            .ToList()
            .ForEach(r => r.Log(this));
        
        $"Changed cell: {Encode(row, col)}".Log(this);
        $"Starting position: {Encode(position.x, position.y)}".Log(this);
        
        "Directions (URDL -> XXXX)".Log(this);
        for (var i = 0; i < directions.Length; i++)
        {
            var pos = Encode(i / size, i % size);
            $"{pos}: {directions[i]}".Log(this);
        }
        
        moduleSelectable.OnFocus += () =>
        {
            if (currentMoveCoroutine != null)
                StopCoroutine(currentMoveCoroutine);
            currentMoveCoroutine = StartCoroutine(MoveForwards());
        };
        
        moduleSelectable.OnDefocus += () =>
        {
            if (currentMoveCoroutine != null)
                StopCoroutine(currentMoveCoroutine);
            currentMoveCoroutine = StartCoroutine(MoveBackwards());
        };

        for (var i = 0; i < segments.Length; i++)
        {
            var idx = i;
            segmentButtons[i].OnInteract += () =>
            {
                ToggleSegment(idx);
                return false;
            };
        }
        
        upButton.OnInteract += () =>
        {
            audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, upButton.transform);
            upButton.AddInteractionPunch();
            TryMove(0);
            return false;
        };
        rightButton.OnInteract += () =>
        {
            audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, rightButton.transform);
            rightButton.AddInteractionPunch();
            TryMove(1);
            return false;
        };
        downButton.OnInteract += () =>
        {
            audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, downButton.transform);
            downButton.AddInteractionPunch();
            TryMove(2);
            return false;
        };
        leftButton.OnInteract += () =>
        {
            audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, leftButton.transform);
            leftButton.AddInteractionPunch();
            TryMove(3);
            return false;
        };
        submitButton.OnInteract += () =>
        {
            if (playerGrid.SequenceEqual(sudokuData.solution))
                StartCoroutine(SolveModule());
            else
            {
                "Strike! Grid does not match the solution.".Log(this);
                StartCoroutine(StrikeModule());
            }
            return false;
        };
        
        if (settings.showVisualizer)
        {
            upButton.OnHighlight += () => debugPanel.SetArrowFacing(directions[position.y * size + position.x][0]);
            rightButton.OnHighlight += () => debugPanel.SetArrowFacing(directions[position.y * size + position.x][1]);
            downButton.OnHighlight += () => debugPanel.SetArrowFacing(directions[position.y * size + position.x][2]);
            leftButton.OnHighlight += () => debugPanel.SetArrowFacing(directions[position.y * size + position.x][3]);
        }
    }

    private bool TryMove(int dirIndex)
    {
        var displayedNumber = GetDisplayedNumber();
        if (!displayedNumber.HasValue)
        {
            "Strike! Attempted to move after setting an invalid number.".Log(this);
            StartCoroutine(StrikeModule());
            return false;
        }
        
        playerGrid[position.y * size + position.x] = displayedNumber.Value;
        if (settings.showVisualizer)
            debugPanel.UpdateCell(position.y, position.x, playerGrid[position.y * size + position.x]);
        
        var currentDirectionData = directions[position.y * size + position.x];
        switch (currentDirectionData[dirIndex])
        {
            case 'U': position.y = (position.y + 1) % size; break;
            case 'R': position.x = (position.x + 1) % size; break;
            case 'D': position.y = (position.y - 1 + size) % size; break;
            case 'L': position.x = (position.x - 1 + size) % size; break;
        }

        SetSegments(playerGrid[position.y * size + position.x]);
        if (settings.showVisualizer)
        {
            debugPanel.UpdateArrowPosition(position.y, position.x);
            debugPanel.SetArrowFacing(directions[position.y * size + position.x][dirIndex]);
        }
        return false;
    }
    
    private void ToggleSegment(int idx)
    {
        currentSegmentState[idx] = !currentSegmentState[idx];
        segments[idx].material = currentSegmentState[idx] ? segmentOnMat : segmentOffMat;
        var number = GetDisplayedNumber();
        if (number.HasValue)
            playerGrid[position.y * size + position.x] = number.Value;
    }
    
    private int? GetDisplayedNumber()
    {
        foreach (var kvp in _segmentLookup.Where(kvp => kvp.Value.SequenceEqual(currentSegmentState)))
            return kvp.Key;
        return null;
    }

    private void SetSegments(int value)
    {
        bool[] states;
        if (!_segmentLookup.TryGetValue(value, out states)) return;
        Array.Copy(states, currentSegmentState, 7);
        for (var i = 0; i < 7; i++)
            segments[i].material = states[i] ? segmentOnMat : segmentOffMat;
    }

    private IEnumerator MoveForwards()
    {
        while (Vector3.Distance(baseTransform.localPosition, forwardTarget) > 0.0001f)
        {
            baseTransform.localPosition = Vector3.MoveTowards(
                baseTransform.localPosition,
                forwardTarget,
                moveSpeed * Time.deltaTime
            );

            yield return null;
        }
        baseTransform.localPosition = forwardTarget;
        currentMoveCoroutine = null;
    }

    private IEnumerator MoveBackwards()
    {
        while (Vector3.Distance(baseTransform.localPosition, backwardTarget) > 0.0001f)
        {
            baseTransform.localPosition = Vector3.MoveTowards(
                baseTransform.localPosition,
                backwardTarget,
                moveSpeed * Time.deltaTime
            );

            yield return null;
        }
        baseTransform.localPosition = backwardTarget;
        currentMoveCoroutine = null;
    }

    private IEnumerator SolveModule()
    {
        module.HandlePass();
        SetSegmentColour(Color.green, _segmentLookup[99]);
        SetSegments(99);
        isSolved = true;
        yield break;
    }

    private IEnumerator StrikeModule()
    {
        module.HandleStrike();
        SetSegmentColour(Color.red, _segmentLookup[99]);
        
        SetSegments(99);
        yield return new WaitForSeconds(0.5f);
        SetSegmentColour(Color.white, _segmentLookup[99]);
        SetSegments(sudokuData.solution[position.y * size + position.x]);
    }

    private void SetSegmentColour(Color colour, bool[] segmentsActive)
    {
        for (var i = 0; i < 7; i++)
        {
            if (!segmentsActive[i]) 
                continue;
            var block = new MaterialPropertyBlock();
            segments[i].GetPropertyBlock(block);
            block.SetColor("_Color", colour);
            segments[i].SetPropertyBlock(block);
        }
    }

    private readonly Dictionary<int, bool[]> _segmentLookup = new Dictionary<int, bool[]>()
    {
        { 1, new[] {false, false, true, false, false, true, false} },
        { 2, new[] {true, false, true, true, true, false, true} },
        { 3, new[] {true, false, true, true, false, true, true} },
        { 4, new[] {false, true, true, true, false, true, false} },
        { 5, new[] {true, true, false, true, false, true, true} },
        { 6, new[] {true, true, false, true, true, true, true} },
        { 7, new[] {true, false, true, false, false, true, false} },
        { 8, new[] {true, true, true, true, true, true, true} },
        { 9, new[] {true, true, true, true, false, true, true} },
        { 0, new[] {true, true, true, false, true, true, true} },
        { 99, new[] {true, true, false, true, false, true, true } },
    };
}
