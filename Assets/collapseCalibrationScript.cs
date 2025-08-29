using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using KModkit;
using UnityEngine;

public class collapseCalibrationScript : MonoBehaviour
{
    public KMAudio Audio;
    public KMBombModule Module;
    public KMSelectable[] buttons;
    public KMSelectable observe, submit;
    public TextMesh screen;
    public MeshRenderer[] Qubits;
    public MeshRenderer[] buttexture;
    public MeshRenderer Glass;
    public Material QubitOnMat, screenMat, FuncButtonMat, FuncButtonOn, Black, GlassMat;

    private static int _moduleIdCounter = 1;
    private int _moduleId = 0;
    private bool _isSolved = false;
    private System.Random rnd = new System.Random();
    private int[] operators = new int[] { 0, 1, 2, 3 };
    private double offset;
    private double[] values = new double[] { 0, 0, 0, 0 };
    private readonly string[] logg = new string[] { "Addition", "Multiplication", "Division", "Exponentiation" };

    private double function(double x, int op)
    {
        double sol = x;
        switch (op)
        {
            case 0:
                sol = Math.Round((x + values[0])%1,4);
                break;
            case 1:
                sol = Math.Round((x * values[1])%1,4);
                break;
            case 2:
                sol = x / values[2];
                int magnitude = (int)Math.Floor(Math.Log10(sol)) * -1 - 1;
                sol = Math.Round(sol * Math.Pow(10, magnitude), 4);
                break;
            case 3:
                sol = Math.Pow(x, values[3]);
                magnitude = (int)Math.Floor(Math.Log10(sol)) * -1 - 1;
                sol = Math.Round(sol * Math.Pow(10, magnitude), 4);
                break;
        }
        return sol;
    }

    private void LookQubits(double x)
    {
        foreach (MeshRenderer cube in Qubits)
        {
            Glass.material = GlassMat;
            double aux = (double)rnd.NextDouble();
            if (aux > x)
            {
                cube.material = screenMat;
            }
            else
            {
                cube.material = QubitOnMat;
            }
        }
    }

    private IEnumerator FuncPressed(int x)
    {
        MeshRenderer childRenderer = buttons[x].GetComponentInChildren<MeshRenderer>();
        childRenderer.material = FuncButtonOn;
        yield return new WaitForSeconds(0.1f);
        childRenderer.material = FuncButtonMat;
    }

    void Start()
    {
        _moduleId = _moduleIdCounter++;
        int butpressed = 0;
        operators = operators.Shuffle().ToArray();
        double initial = Math.Round((double)rnd.NextDouble(),4);
        Debug.LogFormat("[Collapse Calibration #{0}] Initial value = {1}", _moduleId, initial);
        offset = Math.Round((double)rnd.NextDouble() * 0.1, 4);
        Debug.LogFormat("[Collapse Calibration #{0}] Offset = {1}", _moduleId, offset);
        values[0] = Math.Round((double)rnd.NextDouble(), 4);
        values[1] = rnd.Next(2, 9);
        values[2] = rnd.Next(2, 9);
        values[3] = rnd.Next(2, 9);
        double current = initial;
        double solution = Math.Floor(((values[0] + offset) * (values[1] + values[2] + values[3])) % 1 * 100) / 100;
        Debug.LogFormat("[Collapse Calibration #{0}] The functions of the buttons are:\n[Collapse Calibration #{0}] {1}", _moduleId, string.Join("\n[Collapse Calibration #" + _moduleId + "] ", Enumerable.Range(0, 4).Select(x => (x + 1) + " --> " + logg[operators[x]] + ", with value: " + values[operators[x]]).ToArray()));
        Debug.LogFormat("[Collapse Calibration #{0}] Solution = {1}", _moduleId, solution);

        observe.OnInteract += delegate ()
        {
            if (butpressed > 0)
            {
                screen.color = new Color32(255, 255, 255, 255);
                screen.text = current.ToString("F4");
                LookQubits(current);
                initial = Math.Round((initial + offset) % 1, 4);
                Audio.PlaySoundAtTransform("OBSSFX", transform);
                current = initial;
                butpressed = 0;
                return false;
            }
            else { return false; }
        };
        submit.OnInteract += delegate ()
        {
            if (butpressed > 0)
            {
                screen.text = current.ToString("F4");
                LookQubits(current);
                if (Math.Floor(current * 100) / 100 == solution)
                {
                    _isSolved = true;
                    Module.HandlePass();
                    screen.color = Color.green;
                    Debug.LogFormat("[Collapse Calibration #{0}] Submitted {1} when base value was {2}, Correct!", _moduleId, current, initial);
                }
                else
                {
                    Module.HandleStrike();
                    screen.color = Color.red;
                    Debug.LogFormat("[Collapse Calibration #{0}] Submitted {1} when base value was {2}, Strike!", _moduleId, current, initial);
                }
                Audio.PlaySoundAtTransform("OBSSFX", transform);
                initial = Math.Round((initial + offset) % 1, 4);
                current = initial;
                butpressed = 0;
                return false;
            }
            else { return false; }
        };
        foreach (KMSelectable button in buttons)
        {
            button.OnInteract += delegate ()
            {
                if (_isSolved == false)
                {
                    int index = Array.IndexOf(buttons, button);
                    current = function(current, operators[index]);
                    butpressed++;
                    StartCoroutine(FuncPressed(index));
                    Audio.PlaySoundAtTransform("ClickSFX", transform);
                    Glass.material = Black;
                    screen.color = new Color32(255, 255, 255, 0);
                    return false;
                }
                return false;
            };
        }
    }

#pragma warning disable 414
    private readonly string TwitchHelpMessage = @"!{0} observe <1-4> [Presses the buttons in said position, then observes. Buttons can be chained with a space] | !{0} submit <1-4> ";
#pragma warning restore 414

    private IEnumerator ProcessTwitchCommand (string Command)
    {
        Command = Command.Trim().ToUpper();
        yield return null;
        string[] Commands = Command.Split(' ');
        for (int i = 1; i < Commands.Length; i++)
        {
            if (!"1234".Contains(Commands[i]) || Commands[i].Length != 1)
            {
                yield return "sendtochaterror!f " + Commands[i] + " is an invalid command.";
                yield break;
            }
        }
        if (Commands[0] == "OBSERVE" || Commands[0] == "O")
        {
            for (int i = 1; i < Commands.Length; i++)
            {
                buttons[int.Parse(Commands[i])-1].OnInteract();
                yield return new WaitForSeconds(0.1f);
            }
            observe.OnInteract();
        }
        else if (Commands[0] == "SUBMIT" || Commands[0] == "S")
        {
            for (int i = 1; i < Commands.Length; i++)
            {
                buttons[int.Parse(Commands[i]) - 1].OnInteract();
                yield return new WaitForSeconds(0.1f);
            }
            submit.OnInteract();
        }
        else
        {
            yield return "sendtochaterror!f " + Commands[0] + " is an invalid command.";
            yield break;
        }
    }
}