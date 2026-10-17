// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:212a; signature and types are provisional.
// Calls: [USER::LOADBITMAP]
// Callers: [FUN_1050_0494, FUN_10b0_0ba6]

undefined2 __cdecl16far FUN_10a0_212a(void)

{
  undefined2 uVar1;
  int *piVar2;
  int iVar3;
  int local_6;
  
  uVar1 = 0x10a0;
  piVar2 = (int *)*(undefined2 *)(DAT_10f8_0096 * 2 + 0xb1);
  if (piVar2 != (int *)0x0) {
    local_6 = 0;
    do {
      uVar1 = CONCAT11(0x10,(char)*piVar2);
      *(undefined1 *)(local_6 + 0x409e) = (char)*piVar2;
      if ((*piVar2 != 0) && (iVar3 = *piVar2 + -0x30, ((undefined2 *)&DAT_10f8_4dee)[iVar3] == 0)) {
        uVar1 = LOADBITMAP(0x10a0,*(undefined2 *)(iVar3 * 2 + 0x60a),0);
        ((undefined2 *)&DAT_10f8_4dee)[iVar3] = uVar1;
      }
      piVar2 = (int *)((int)piVar2 + 3);
      local_6 = local_6 + 1;
    } while (local_6 < 0x10);
  }
  return uVar1;
}


