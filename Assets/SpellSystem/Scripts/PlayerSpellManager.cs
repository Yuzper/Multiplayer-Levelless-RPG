using System.Collections;
using System.Collections.Generic;
using Unity.Barracuda;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerSpellManager : CharacterSpellManager
{

    private int[,] drawingGrid;
    private int gridWidth = 100; // Set grid width
    private int gridHeight = 100; // Set grid height

    [Header("Rune Drawing")]
    [Tooltip("How much of the screen height the square drawing area in the middle of the screen covers. 0.65 is about 700 px at 1080p, the size the runes were drawn at before")]
    [SerializeField] float drawAreaScreenHeightFraction = 0.65f;
    [Tooltip("Fills the cells between last frame's and this frame's mouse position, so a fast stroke becomes a solid line instead of a dotted one. Turn it off to compare recognition with the old dotted lines")]
    [SerializeField] bool fillGapsBetweenFrames = true;
    [Tooltip("If the model's best guess is less sure than this (0 to 1), the rune is not recognized and no spell is equipped. The console logs every prediction, so you can see what values real runes get")]
    [Range(0, 1)] [SerializeField] float minimumSpellConfidence = 0.5f;
    private Vector2Int previousGridPosition = new Vector2Int(-1, -1);

    protected override void Awake()
    {
        base.Awake();
        drawingGrid = new int[gridWidth, gridHeight];
    }

    protected override void Update()
    {
        if(IsOwner)
        {
            if (PlayerInputManager.instance.isDrawing)
            {
                Draw();
            }
            else if(PlayerInputManager.instance.doneDrawing)
            {
                PlayerInputManager.instance.doneDrawing = false;
                FinishedDrawingRune();
            }
        }



        //if(IsOwner)
        //{
        //    if (PlayerInputManager.instance.inSpellMode)
        //    {
        //        if(character.characterSpellManager.equippedSpell.GetType() == typeof(BeamSpell)) 
        //        {
        //            if (PlayerInputManager.instance.castSpellHold)
        //            {
        //                //TODO continue here
        //            } 
        //        }
        //        else if (PlayerInputManager.instance.castSpell)
        //        {
        //            PlayerInputManager.instance.castSpell = false;
        //            if (character.characterNetworkManager.currentMana.Value < equippedSpell.manaCost) return;
        //            character.characterNetworkManager.currentMana.Value -= equippedSpell.manaCost;
        //            equippedSpell.UseSpell(character);
        //        }
        //    }
        //}
    }

    public override void SpawnHandVFX()
    {
        base.SpawnHandVFX();
    }

    public override void RemoveHandVFX()
    {
        base.RemoveHandVFX();
    }

    private void FinishedDrawingRune()
    {
        //PrintDrawingGrid();

        // Example input data (should match the expected input shape and size)
        float[] inputData = new float[drawingGrid.GetLength(0) * drawingGrid.GetLength(1)];
        for (int i = 0; i < gridWidth; i++)
        {
            for (int j = 0; j < gridHeight; j++)
            {
                int index = i * gridWidth + j;
                inputData[index] = drawingGrid[i, j];
            }
        }

        // Call the inference (prediction) method
        var predictedList = PlayerInputManager.instance.onnxModel.RunInference(inputData);
        int maxIndex = 0;
        float maxValue = predictedList[0];

        for (int i = 1; i < predictedList.Length; i++)
        {
            if (predictedList[i] > maxValue)
            {
                maxValue = predictedList[i];
                maxIndex = i;
            }
        }

        // THE MODEL GIVES A PROBABILITY FOR EVERY SPELL. IF EVEN ITS BEST GUESS IS UNSURE, THE DRAWING WAS PROBABLY A SCRIBBLE, SO WE EQUIP NOTHING
        if (maxValue >= minimumSpellConfidence)
        {
            EquipMostLikelySpell(maxIndex);
        }
        else
        {
            PlayerUIManager.instance.playerUIPopUpManager.SendAbilityAndResourceErrorPopUp("Rune Not Recognized!");
        }

        drawingGrid = new int[gridWidth, gridHeight];
        previousGridPosition = new Vector2Int(-1, -1);
    }

    private void Draw()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Vector2Int gridPosition = GetGridPosition(mousePosition);

        if (IsValidGridPosition(gridPosition))
        {
            drawingGrid[gridPosition.x, gridPosition.y] = 1;
            // Add visual feedback for drawing here (e.g., draw a pixel or sprite at gridPosition)

            // THE MOUSE CAN MOVE SEVERAL CELLS IN ONE FRAME, SO WE ALSO FILL THE CELLS BETWEEN LAST FRAME'S POSITION AND THIS ONE
            if (fillGapsBetweenFrames && IsValidGridPosition(previousGridPosition))
            {
                FillGridCellsBetween(previousGridPosition, gridPosition);
            }
        }

        // IF THE MOUSE LEFT THE DRAWING AREA THIS IS INVALID, SO WE DO NOT CONNECT THE POINT WHERE IT COMES BACK IN
        previousGridPosition = gridPosition;
    }

    // MARKS EVERY CELL ON THE STRAIGHT LINE BETWEEN TWO CELLS (THE TWO END CELLS ARE MARKED BY "Draw")
    private void FillGridCellsBetween(Vector2Int from, Vector2Int to)
    {
        int steps = Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y));

        for (int step = 1; step < steps; step++)
        {
            float t = step / (float)steps;
            Vector2Int cell = new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(from.x, to.x, t)), Mathf.RoundToInt(Mathf.Lerp(from.y, to.y, t)));

            if (IsValidGridPosition(cell))
            {
                drawingGrid[cell.x, cell.y] = 1;
            }
        }
    }

    private Vector2Int GetGridPosition(Vector2 mousePosition)
    {
        // Calculate the center of the screen
        float screenCenterX = Screen.width / 2f;
        float screenCenterY = Screen.height / 2f;

        // THE DRAWING AREA SCALES WITH THE SCREEN HEIGHT (LIKE THE REST OF THE UI), SO IT COVERS THE SAME PART OF THE SCREEN AT EVERY RESOLUTION
        float drawAreaSize = Screen.height * drawAreaScreenHeightFraction;
        float drawAreaHalfSize = drawAreaSize / 2f;

        // Check if the mouse position is within the drawing area
        if (mousePosition.x >= screenCenterX - drawAreaHalfSize && mousePosition.x <= screenCenterX + drawAreaHalfSize &&
            mousePosition.y >= screenCenterY - drawAreaHalfSize && mousePosition.y <= screenCenterY + drawAreaHalfSize)
        {
            // Convert mouse position to grid coordinates relative to the drawing area
            int x = Mathf.FloorToInt((mousePosition.x - (screenCenterX - drawAreaHalfSize)) * gridWidth / drawAreaSize);
            int y = Mathf.FloorToInt((mousePosition.y - (screenCenterY - drawAreaHalfSize)) * gridHeight / drawAreaSize);
            return new Vector2Int(x, y);
        }

        // Return an invalid position if the mouse is outside the drawing area
        return new Vector2Int(-1, -1);
    }

    private bool IsValidGridPosition(Vector2Int position)
    {
        return position.x >= 0 && position.x < gridWidth && position.y >= 0 && position.y < gridHeight;
    }

    private void PrintDrawingGrid()
    {
        string gridOutput = "";
        for (int y = gridHeight - 1; y >= 0; y--) // Print from top to bottom
        {
            for (int x = 0; x < gridWidth; x++)
            {
                gridOutput += drawingGrid[x, y].ToString() + " ";
            }
            gridOutput += "\n";
        }
        Debug.Log(gridOutput);
    }

}
