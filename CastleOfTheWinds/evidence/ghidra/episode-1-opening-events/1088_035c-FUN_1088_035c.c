// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:035c; signature and types are provisional.
// Calls: [FUN_1068_0066, FUN_1088_0436, FUN_1088_0534, FUN_1010_0b3c, FUN_1068_06d4]
// Callers: [FUN_1088_02b4]

void __cdecl16far FUN_1088_035c(void)

{
  int iVar1;
  undefined2 *puVar2;
  char *pcVar3;
  uint uVar4;
  uint uVar5;
  int unaff_BP;
  bool bVar6;
  int local_e;
  uint local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar1 = *DAT_10f8_4dea;
  local_e = 0;
  for (uVar5 = iVar1 + 0x28; uVar5 < iVar1 + 0x73U; uVar5 = uVar5 + 5) {
    puVar2 = (undefined2 *)*(undefined2 *)(uVar5 + 3);
    if (puVar2 != (undefined2 *)0x0) {
      pcVar3 = (char *)*puVar2;
      if (*pcVar3 == '\x12') {
        local_8 = *(uint *)(pcVar3 + 0x12);
        local_6 = *(int *)(pcVar3 + 0x14);
        uVar4 = (uint)(byte)pcVar3[1];
        if (1 < uVar4) {
          while (1 < uVar4) {
            FUN_1010_0b3c(&local_8,10,0);
            uVar4 = uVar4 - 1;
          }
        }
        bVar6 = CARRY2(DAT_10f8_4c62,local_8);
        DAT_10f8_4c62 = DAT_10f8_4c62 + local_8;
        DAT_10f8_4c64 = DAT_10f8_4c64 + local_6 + (uint)bVar6;
        FUN_1068_06d4(local_e,DAT_10f8_4dea,puVar2);
        FUN_1068_0066(puVar2);
      }
      else if ((*pcVar3 == '\x10') && (pcVar3[1] == '\r')) {
        FUN_1088_0534(puVar2);
      }
      else if ((pcVar3[9] & 0x80U) != 0) {
        FUN_1088_0436(puVar2);
      }
    }
    local_e = local_e + 1;
  }
  return;
}


